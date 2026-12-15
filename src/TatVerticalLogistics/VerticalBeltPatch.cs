using System;
using HarmonyLib;
using UnityEngine;

namespace TatVerticalLogistics
{
    internal static class BeltRouteSession
    {
        internal static bool InDetermine;
        internal static bool Automatic;
        internal static bool ManualOverride;

        private static bool observed;
        private static bool ownsNativeTrue;
        private static int lastStage = -1;
        private static int lastStartObject;
        private static bool lastNativeValue;
        private static bool originalNativeValue;
        private static bool hasOriginalNativeValue;
        private static BuildTool_Path currentTool;

        private static void RestoreNativeValue()
        {
            if (!ownsNativeTrue || ManualOverride || currentTool == null) return;
            try { currentTool.forceVertical = originalNativeValue; }
            catch { /* Tool may already have been destroyed. */ }
        }

        internal static void ResetTool()
        {
            RestoreNativeValue();
            InDetermine = false;
            Automatic = false;
            ManualOverride = false;
            observed = false;
            lastStage = -1;
            lastStartObject = 0;
            lastNativeValue = false;
            currentTool = null;
            ownsNativeTrue = false;
            hasOriginalNativeValue = false;
        }

        internal static void FeatureToggled(bool enabled)
        {
            if (!enabled)
            {
                RestoreNativeValue();
                ownsNativeTrue = false;
            }
            ManualOverride = false;
            observed = false;
            lastStage = -1;
            lastStartObject = 0;
        }

        internal static void BeforePreview(BuildTool_Path tool, int stage, bool belt)
        {
            InDetermine = true;
            currentTool = tool;

            int startObject = tool.startObjectId;
            bool newDrag = BeltRoutingPolicy.IsNewDrag(stage, lastStage, observed,
                startObject != lastStartObject);
            if (newDrag) ManualOverride = false;

            bool tabPressed = false;
            if (stage == 1)
            {
                try { tabPressed = VFInput._switchBeltsPathForHeight; }
                catch (Exception ex)
                {
                    Plugin.ReportCompatibility("read the belt vertical-mode hotkey", ex);
                }
            }

            // The game processes Tab after this prefix. On its first press the field changes
            // from our automatic vertical default to vanilla ramp mode. Do not overwrite that
            // press and let the player keep manual control for the rest of this drag.
            bool nativeChanged = !newDrag && lastStage == 1 && stage == 1 &&
                                  tool.forceVertical != lastNativeValue;
            if (BeltRoutingPolicy.ManualTookOver(tabPressed, nativeChanged, ManualOverride))
                ManualOverride = true;

            bool feature = Plugin.Config != null && Plugin.Config.VerticalFirst.Value;
            bool unlocked = Progression.IsUnlocked();
            Automatic = feature && unlocked && belt && !ManualOverride;

            if (Automatic)
            {
                // Remember the pre-mod value once per tool session so closing the tool or
                // disabling the feature cannot leave a mod-written true behind. If the player
                // presses Tab, ManualOverride makes restoration intentionally stop.
                if (!hasOriginalNativeValue)
                {
                    originalNativeValue = tool.forceVertical;
                    hasOriginalNativeValue = true;
                }
                tool.forceVertical = true;
                ownsNativeTrue = true;
            }

            lastStage = stage;
            lastStartObject = startObject;
            lastNativeValue = tool.forceVertical;
            observed = true;
        }

        internal static void AfterPreview(BuildTool_Path tool)
        {
            InDetermine = false;
            lastNativeValue = tool.forceVertical;
        }
    }

    internal static class Progression
    {
        internal static bool IsUnlocked()
        {
            try
            {
                var history = GameMain.history;
                if (history == null) return false;
                if (history.beltVerticalConstruction) return true;
                try { return history.TechUnlocked(BeltRoutingPolicy.SlopeLimitTechId); }
                catch { return false; }
            }
            catch { return false; }
        }
    }

    /// <summary>
    /// Enables the game's built-in forceVertical routing mode by default after the slope-limit
    /// unlock. The native solver creates the short vertical transition and level tail; these
    /// patches never create/move/delete path points or bypass collision and port validation.
    /// </summary>
    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path.DeterminePreviews))]
    internal static class VerticalBeltPreviewPatch
    {
        [HarmonyPrefix]
        private static void Prefix(BuildTool_Path __instance)
        {
            try
            {
                int stage = __instance.controller.cmd.stage;
                bool belt = __instance.handPrefabDesc != null && __instance.handPrefabDesc.isBelt;
                BeltRouteSession.BeforePreview(__instance, stage, belt);
            }
            catch (Exception ex)
            {
                BeltRouteSession.InDetermine = false;
                Plugin.ReportCompatibility("update belt preview state", ex);
            }
        }

        [HarmonyPostfix]
        private static void Postfix(BuildTool_Path __instance)
        {
            BeltRouteSession.AfterPreview(__instance);
        }
    }

    [HarmonyPatch(typeof(PlanetAuxData), nameof(PlanetAuxData.SnapLineNonAlloc))]
    internal static class VerticalBeltSamplerPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref bool forceVertical, Vector3 begin, Vector3 end)
        {
            if (!BeltRouteSession.InDetermine || !BeltRouteSession.Automatic) return;

            try
            {
                // The native parameter is passed by value; changing it here affects only this
                // sampling call and does not alter the player's visible toggle state.
                float threshold = Plugin.Config?.HeightThreshold.Value ??
                                  BeltRoutingPolicy.DefaultHeightThreshold;
                float rise = end.magnitude - begin.magnitude;
                forceVertical = BeltRoutingPolicy.ShouldEngage(true, true, true, rise,
                    threshold, false);
            }
            catch (Exception ex)
            {
                Plugin.ReportCompatibility("evaluate belt endpoint height", ex);
            }
        }
    }

    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path._OnClose))]
    internal static class VerticalBeltClosePatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            BeltRouteSession.ResetTool();
        }
    }
}
