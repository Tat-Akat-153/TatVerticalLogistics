using System;
using HarmonyLib;
using UnityEngine;

namespace TatVerticalLogistics
{
    internal static class BeltRouteSession
    {
        private static BuildTool_Path currentTool;
        private static bool hasNativeOriginal;
        private static bool originalForceVertical;

        private static bool observed;
        private static int lastStage = -1;
        private static int lastStartObject;

        private static int determineDepth;
        private static bool dragActive;
        private static bool hasSelection;
        private static BeltRouteMode selectedMode = BeltRouteMode.Ramp;
        private static RouteModeMemory memory;

        private static bool hasAppliedNative;

        private static int cycleRequestFrame = -1;
        private static int cycleConsumedFrame = -1;
        private static bool cyclePending;

        [ThreadStatic]
        internal static bool NativeReverseCall;

        private static BuildTool_Path InputTool
        {
            get
            {
                try
                {
                    return GameMain.mainPlayer?.controller?.actionBuild?.pathTool ?? currentTool;
                }
                catch { return currentTool; }
            }
        }

        private static bool IsBeltTool(BuildTool_Path tool)
        {
            try
            {
                return tool != null && tool.controller != null &&
                       tool.controller.cmd.stage == 1 &&
                       tool.handPrefabDesc != null && tool.handPrefabDesc.isBelt &&
                       Progression.IsUnlocked();
            }
            catch { return false; }
        }

        internal static bool IsDragActive => IsBeltTool(InputTool);

        private static void CaptureTool(BuildTool_Path tool)
        {
            if (tool == null) return;
            if (currentTool != null && !ReferenceEquals(currentTool, tool) && hasNativeOriginal)
            {
                RestoreNativeField();
                hasNativeOriginal = false;
            }

            currentTool = tool;
            if (!hasNativeOriginal)
            {
                originalForceVertical = tool.forceVertical;
                hasNativeOriginal = true;
            }
        }

        private static void RestoreNativeField()
        {
            if (currentTool != null && hasNativeOriginal)
            {
                try { currentTool.forceVertical = originalForceVertical; }
                catch { /* Unity may already have destroyed the tool. */ }
            }
            hasAppliedNative = false;
        }

        private static void ClearActiveSelection()
        {
            hasSelection = false;
            selectedMode = BeltRouteMode.Ramp;
            hasAppliedNative = false;
        }

        private static void ReleaseActiveSelection()
        {
            if (hasAppliedNative) RestoreNativeField();
            ClearActiveSelection();
        }

        internal static void OnConfiguredModeChanged(BeltRouteMode mode)
        {
            // Direct config edits affect the next drag. The active segment keeps its current
            // selectedMode until Tab or the next new segment.
            Memory.Remember(mode);
        }

        internal static void ResetTool()
        {
            RestoreNativeField();
            determineDepth = 0;
            dragActive = false;
            observed = false;
            lastStage = -1;
            lastStartObject = 0;
            cycleRequestFrame = -1;
            cycleConsumedFrame = -1;
            cyclePending = false;
            ClearActiveSelection();
            currentTool = null;
            hasNativeOriginal = false;
        }

        private static RouteModeMemory Memory
        {
            get
            {
                if (memory == null)
                {
                    memory = new RouteModeMemory(Plugin.Config != null
                        ? Plugin.Config.RememberedMode.Value
                        : BeltRoutingPolicy.InitialRememberedMode);
                }
                return memory;
            }
        }

        internal static void BeforePreview(BuildTool_Path tool, int stage, bool belt)
        {
            determineDepth++;
            CaptureTool(tool);

            int startObject = tool.startObjectId;
            bool newDrag = BeltRoutingPolicy.IsNewDrag(stage, lastStage, observed,
                startObject != lastStartObject);
            if (newDrag)
            {
                if (hasAppliedNative) RestoreNativeField();
                ClearActiveSelection();
            }

            dragActive = belt && stage == 1 && Progression.IsUnlocked();

            if (!dragActive)
            {
                ReleaseActiveSelection();
                cyclePending = false;
            }
            else
            {
                if (!hasSelection)
                {
                    selectedMode = Memory.StartDrag();
                    hasSelection = true;
                }

                if (cyclePending && cycleConsumedFrame != Time.frameCount)
                {
                    cyclePending = false;
                    cycleConsumedFrame = Time.frameCount;
                    CycleFromCurrentSelection();
                }

                ApplyNativeField(tool, selectedMode);
            }

            lastStage = stage;
            lastStartObject = startObject;
            observed = true;
        }

        internal static void AfterPreview()
        {
            if (determineDepth > 0) determineDepth--;
        }

        private static void ApplyNativeField(BuildTool_Path tool, BeltRouteMode mode)
        {
            tool.forceVertical = mode != BeltRouteMode.Ramp;
            hasAppliedNative = true;
        }

        internal static bool RequestCycle()
        {
            if (!IsDragActive) return false;
            int frame = Time.frameCount;
            if (cycleConsumedFrame == frame) return true;
            if (cycleRequestFrame != frame)
            {
                cycleRequestFrame = frame;
                cyclePending = true;
            }
            return true;
        }

        internal static void SegmentCompleted()
        {
            // The remembered mode intentionally survives segment completion. Only the active
            // preview ownership and pending input are cleared; the next new drag reloads it.
            ReleaseActiveSelection();
            cyclePending = false;
        }

        internal static void HandleNativeHeightKey(ref bool pressed)
        {
            if (!pressed || !IsDragActive) return;

            // Tab is fixed as the three-state cycle in v3.1+. Consume the game's two-state
            // toggle so one press advances exactly one mode.
            pressed = false;
            RequestCycle();
        }

        private static void CycleFromCurrentSelection()
        {
            if (!hasSelection)
            {
                selectedMode = Memory.StartDrag();
                hasSelection = true;
            }

            selectedMode = Memory.Cycle(selectedMode);
            RememberSelectedMode();
            if (currentTool != null) ApplyNativeField(currentTool, selectedMode);

            string text = ModeText(selectedMode);
            Log.Info("Belt route mode remembered: " + BeltRoutingPolicy.ModeId(selectedMode));
            try { UIRealtimeTip.Popup(text, true, 0); }
            catch { /* Logging is the fallback notification. */ }
        }

        private static void RememberSelectedMode()
        {
            if (Plugin.Config == null) return;
            try
            {
                // ConfigEntry<T>.Value persists immediately when SaveOnConfigSet is enabled.
                Plugin.Config.RememberedMode.Value = selectedMode;
            }
            catch (Exception ex)
            {
                Log.Debug("Could not persist remembered belt mode: " + ex.Message);
            }
        }

        internal static string ModeText(BeltRouteMode mode)
        {
            switch (BeltRoutingPolicy.Normalize(mode))
            {
                case BeltRouteMode.VerticalThenHorizontal:
                    return "传送带：先升降，后水平（已记住） / Belt: vertical then horizontal (remembered)";
                case BeltRouteMode.HorizontalThenVertical:
                    return "传送带：先水平，后升降（已记住） / Belt: horizontal then vertical (remembered)";
                default:
                    return "传送带：斜坡（已记住） / Belt: ramp (remembered)";
            }
        }

        internal static bool TryGetSamplerMode(out BeltRouteMode mode)
        {
            mode = selectedMode;
            return !NativeReverseCall && determineDepth > 0 && dragActive && hasSelection;
        }

        internal static bool GetReverseBeginFlat()
        {
            if (currentTool == null) return true;
            try
            {
                int destination = currentTool.castObjectId;
                return destination <= 0 || currentTool.ObjectIsBelt(destination);
            }
            catch { return true; }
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
                BeltRouteSession.AfterPreview();
                Plugin.ReportCompatibility("update belt preview state", ex);
            }
        }

        [HarmonyPostfix]
        private static void Postfix()
        {
            BeltRouteSession.AfterPreview();
        }
    }

    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path.CreatePrebuilds))]
    internal static class VerticalBeltSegmentPatch
    {
        [HarmonyPostfix]
        private static void Postfix() => BeltRouteSession.SegmentCompleted();
    }

    [HarmonyPatch(typeof(VFInput), nameof(VFInput._switchBeltsPathForHeight), MethodType.Getter)]
    internal static class VerticalBeltTabPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            try
            {
                if (__result) BeltRouteSession.HandleNativeHeightKey(ref __result);
            }
            catch (Exception ex)
            {
                Plugin.ReportCompatibility("cycle belt route mode", ex);
            }
        }
    }

    [HarmonyPatch(typeof(PlanetAuxData), nameof(PlanetAuxData.SnapLineNonAlloc))]
    internal static class VerticalBeltSamplerPatch
    {
        [ThreadStatic]
        private static Vector3[] reverseBuffer;

        [HarmonyPrefix]
        private static bool Prefix(PlanetAuxData __instance, Vector3 begin, Vector3 end,
            int path, bool geodesic, bool begin_flat, Vector3[] snaps, ref bool forceVertical,
            ref float maxGridSlope, bool useOldPath, ref int __result)
        {
            if (BeltRouteSession.NativeReverseCall) return true;

            try
            {
                BeltRouteMode mode;
                if (!BeltRouteSession.TryGetSamplerMode(out mode)) return true;

                // The remembered selection is authoritative for flat and elevated routes alike.
                forceVertical = mode != BeltRouteMode.Ramp;
                if (mode != BeltRouteMode.HorizontalThenVertical) return true;

                return TryHorizontalLast(__instance, begin, end, path, geodesic,
                    snaps, ref maxGridSlope, useOldPath, ref __result);
            }
            catch (Exception ex)
            {
                Plugin.ReportCompatibility("sample horizontal-last belt route", ex);
                forceVertical = true;
                return true;
            }
        }

        private static bool TryHorizontalLast(PlanetAuxData aux, Vector3 begin, Vector3 end,
            int path, bool geodesic, Vector3[] snaps, ref float maxGridSlope,
            bool useOldPath, ref int __result)
        {
            if (snaps == null || snaps.Length < 4) return true;
            if (reverseBuffer == null || reverseBuffer.Length < snaps.Length)
                reverseBuffer = new Vector3[snaps.Length];

            float originalSlope = maxGridSlope;
            int count;
            try
            {
                BeltRouteSession.NativeReverseCall = true;
                count = aux.SnapLineNonAlloc(end, begin, path, geodesic,
                    BeltRouteSession.GetReverseBeginFlat(), reverseBuffer, true,
                    ref maxGridSlope, false);
            }
            catch (Exception ex)
            {
                Log.Debug("Reversed native belt sampling failed; using forward native route: " + ex.Message);
                maxGridSlope = originalSlope;
                return true;
            }
            finally
            {
                BeltRouteSession.NativeReverseCall = false;
            }

            if (count < 2 || count > snaps.Length)
            {
                maxGridSlope = originalSlope;
                return true;
            }

            RouteGeometry.ReverseInto(reverseBuffer, count, snaps);
            snaps[0] = begin;
            snaps[count - 1] = end;
            __result = count;

            Log.Debug("Horizontal-last native reverse sample: " + count + " points, rise=" +
                      (end.magnitude - begin.magnitude).ToString("0.00"));
            return false;
        }
    }

    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path._OnOpen))]
    internal static class VerticalBeltOpenPatch
    {
        [HarmonyPostfix]
        private static void Postfix() => BeltRouteSession.ResetTool();
    }

    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path._OnClose))]
    internal static class VerticalBeltClosePatch
    {
        [HarmonyPostfix]
        private static void Postfix() => BeltRouteSession.ResetTool();
    }
}
