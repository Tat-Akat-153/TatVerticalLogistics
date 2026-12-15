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
        private static bool manualOverride;
        private static bool hasSelection;
        private static bool autoLongEngaged;
        private static BeltRouteMode selectedMode = BeltRouteMode.Ramp;

        private static bool hasAppliedNative;
        private static bool appliedNativeVertical;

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

        private static void ClearSelection()
        {
            manualOverride = false;
            hasSelection = false;
            autoLongEngaged = false;
            selectedMode = BeltRouteMode.Ramp;
            hasAppliedNative = false;
        }

        private static void ReleaseSelection()
        {
            if (hasAppliedNative) RestoreNativeField();
            ClearSelection();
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
            ClearSelection();
            currentTool = null;
            hasNativeOriginal = false;
        }

        internal static void ConfigurationChanged()
        {
            if (manualOverride) return;
            ReleaseSelection();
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
                ClearSelection();
            }

            dragActive = belt && stage == 1 && Progression.IsUnlocked();

            if (!newDrag) DetectExternalNativeToggle(tool);

            if (!dragActive)
            {
                if (hasAppliedNative || manualOverride) ReleaseSelection();
                cyclePending = false;
            }
            else
            {
                if (!manualOverride && Plugin.Config != null && Plugin.Config.AutomaticEnabled &&
                    !hasSelection)
                {
                    selectedMode = ResolveConfiguredDefault();
                    hasSelection = true;
                }
                else if (!manualOverride && Plugin.Config != null &&
                         !Plugin.Config.AutomaticEnabled && hasAppliedNative)
                {
                    ReleaseSelection();
                }

                // A key observed before DeterminePreviews is applied after new-drag reset and
                // automatic-default selection, exactly once for this frame.
                if (cyclePending && cycleConsumedFrame != Time.frameCount)
                {
                    cyclePending = false;
                    cycleConsumedFrame = Time.frameCount;
                    CycleFromCurrentSelection();
                }

                if (hasSelection) ApplyNativeField(tool, selectedMode);
            }

            lastStage = stage;
            lastStartObject = startObject;
            observed = true;
        }

        internal static void AfterPreview()
        {
            if (determineDepth > 0) determineDepth--;
        }

        private static void DetectExternalNativeToggle(BuildTool_Path tool)
        {
            if (manualOverride || !dragActive || !hasAppliedNative) return;
            if (tool.forceVertical == appliedNativeVertical) return;

            // Another input path changed the native boolean. Respect it for this drag. This also
            // covers vanilla Tab if the player configures a different custom cycle key.
            manualOverride = true;
            hasSelection = true;
            autoLongEngaged = true;
            selectedMode = tool.forceVertical
                ? BeltRouteMode.VerticalThenHorizontal
                : BeltRouteMode.Ramp;
            appliedNativeVertical = tool.forceVertical;
            Log.Debug("External native vertical toggle detected; manual control for this drag.");
        }

        private static BeltRouteMode ResolveConfiguredDefault()
        {
            var config = Plugin.Config;
            if (config == null) return BeltRouteMode.VerticalThenHorizontal;
            return BeltRoutingPolicy.ResolveDefault(config.DefaultMode.Value, 0f,
                config.LongBeltDistance.Value);
        }

        private static void ApplyNativeField(BuildTool_Path tool, BeltRouteMode mode)
        {
            appliedNativeVertical = mode != BeltRouteMode.Ramp;
            tool.forceVertical = appliedNativeVertical;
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
            // CreatePrebuilds also fires at the end of a continuous-build chain. Do not carry
            // a manual mode into the next segment even if startObjectId remains unchanged.
            if (manualOverride || hasSelection) ReleaseSelection();
            autoLongEngaged = false;
            cyclePending = false;
        }

        internal static bool HandleConfiguredCycleKey()
        {
            try
            {
                if (Plugin.Config == null || !Plugin.Config.CycleModeKey.Value.IsDown())
                    return false;
                return RequestCycle();
            }
            catch (Exception ex)
            {
                Plugin.ReportCompatibility("read configured route-cycle key", ex);
                return false;
            }
        }

        internal static void HandleNativeHeightKey(ref bool pressed)
        {
            if (!pressed || !IsDragActive) return;

            bool ownsTab = Plugin.Config?.CycleModeKey.Value.MainKey == KeyCode.Tab;
            if (!ownsTab) return;

            // Prevent the game's two-state toggle from also processing this press. The three
            // state request is consumed by the next DeterminePreviews call.
            pressed = false;
            RequestCycle();
        }

        private static void CycleFromCurrentSelection()
        {
            if (!hasSelection)
            {
                selectedMode = ResolveConfiguredDefault();
                hasSelection = true;
            }

            selectedMode = BeltRoutingPolicy.NextMode(selectedMode);
            manualOverride = true;
            autoLongEngaged = selectedMode == BeltRouteMode.HorizontalThenVertical;
            if (currentTool != null) ApplyNativeField(currentTool, selectedMode);

            string text = ModeText(selectedMode);
            Log.Info("Belt route mode: " + BeltRoutingPolicy.ModeId(selectedMode));
            try { UIRealtimeTip.Popup(text, true, 0); }
            catch { /* Logging is the fallback notification. */ }
        }

        internal static string ModeText(BeltRouteMode mode)
        {
            switch (mode)
            {
                case BeltRouteMode.VerticalThenHorizontal:
                    return "传送带：先升降，后水平 / Belt: vertical then horizontal";
                case BeltRouteMode.HorizontalThenVertical:
                    return "传送带：先水平，后升降 / Belt: horizontal then vertical";
                default:
                    return "传送带：斜坡 / Belt: ramp";
            }
        }

        internal static bool TryGetSamplerMode(Vector3 begin, Vector3 end,
            out BeltRouteMode mode)
        {
            mode = BeltRouteMode.Ramp;
            if (NativeReverseCall || determineDepth == 0 || !dragActive || !hasSelection)
                return false;

            if (!manualOverride && Plugin.Config != null &&
                Plugin.Config.DefaultMode.Value == DefaultBeltRouteMode.AutoLong)
            {
                float routeLength = EstimateRouteLength(begin, end);
                if (routeLength > 0.05f)
                {
                    // Do not lock "short" during the first few frames: the player may keep
                    // extending this same drag. Once long, keep horizontal-last for this segment.
                    selectedMode = BeltRoutingPolicy.UpdateAutoLong(ref autoLongEngaged,
                        routeLength, Plugin.Config.LongBeltDistance.Value);
                }
            }

            mode = selectedMode;
            return true;
        }

        internal static bool HasUsableHeight(Vector3 begin, Vector3 end)
        {
            float rise = end.magnitude - begin.magnitude;
            if (Math.Abs(rise) < 0.01f) return false;
            if (manualOverride) return true;
            float threshold = Plugin.Config?.HeightThreshold.Value ??
                              BeltRoutingPolicy.DefaultHeightThreshold;
            return BeltRoutingPolicy.HasMeaningfulHeightDifference(rise, threshold);
        }

        internal static bool GetReverseBeginFlat()
        {
            if (currentTool == null) return true;
            try
            {
                // Match the ordinary start rule at the original destination: free points and
                // belt-to-belt connections keep a flat lead-in; non-belt building ports may use
                // their native sloped connection rules. The final endpoint transform is restored
                // after sampling and all original port/collision validation remains active.
                int destination = currentTool.castObjectId;
                return destination <= 0 || currentTool.ObjectIsBelt(destination);
            }
            catch { return true; }
        }

        private static float EstimateRouteLength(Vector3 begin, Vector3 end)
        {
            float direct = HorizontalDistance(begin, end);
            try
            {
                var tool = currentTool;
                int count = tool.pathPointCount;
                var points = tool.pathPoints;
                if (points == null || count < 2 || count > points.Length || count > 512)
                    return direct;
                if ((points[0] - begin).sqrMagnitude > 9f) return direct;

                // pathPoints still contains the previous preview at prefix time. If its last
                // point is far from the current cursor, this is a new drag (or a major cursor
                // jump), not a valid source of accumulated turns. In particular, do not let a
                // previous long route classify a new short segment as long at the same port.
                float tail = HorizontalDistance(points[count - 1], end);
                if (tail > Mathf.Max(8f, direct + 4f)) return direct;

                float length = tail;
                for (int i = 1; i < count; i++)
                    length += HorizontalDistance(points[i - 1], points[i]);
                return Mathf.Max(direct, length);
            }
            catch { return direct; }
        }

        internal static float HorizontalDistance(Vector3 begin, Vector3 end)
        {
            float r1 = begin.magnitude;
            float r2 = end.magnitude;
            if (r1 < 0.001f || r2 < 0.001f) return Vector3.Distance(begin, end);
            float dot = Vector3.Dot(begin, end) / (r1 * r2);
            float angle = Mathf.Acos(Mathf.Clamp(dot, -1f, 1f));
            return Mathf.Max(r1, r2) * angle;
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
                if (!BeltRouteSession.TryGetSamplerMode(begin, end, out mode)) return true;

                if (!BeltRouteSession.HasUsableHeight(begin, end))
                {
                    forceVertical = false;
                    return true;
                }

                forceVertical = mode != BeltRouteMode.Ramp;
                if (mode != BeltRouteMode.HorizontalThenVertical) return true;

                return TryHorizontalLast(__instance, begin, end, path, geodesic,
                    snaps, ref maxGridSlope, useOldPath, ref __result);
            }
            catch (Exception ex)
            {
                Plugin.ReportCompatibility("sample horizontal-first belt route", ex);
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

            // Native result is end -> begin. Restore the begin -> end travel direction expected
            // by every later preview, material, collision and construction step.
            RouteGeometry.ReverseInto(reverseBuffer, count, snaps);
            snaps[0] = begin;
            snaps[count - 1] = end;
            __result = count;

            Log.Debug("Horizontal-first native reverse sample: " + count + " points, rise=" +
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
