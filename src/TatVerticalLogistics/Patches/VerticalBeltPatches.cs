using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace TatVerticalLogistics.Patches
{
    /// <summary>
    /// Replaces the native sampling call with a horizontal baseline and then refines the final
    /// pathPoints after native port insertion/cleanup, immediately before BuildPreview creation.
    /// A call-site transpiler is used instead of a global prefix so pipes and blueprints are untouched.
    /// </summary>
    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path.DeterminePreviews))]
    internal static class BeltDeterminePreviewsPatch
    {
        private static MethodInfo nativeSnap;
        private static MethodInfo replacementSnap;
        private static bool transpilerFailed;

        private static MethodInfo NativeSnap => nativeSnap ??= AccessTools.Method(typeof(PlanetAuxData),
            nameof(PlanetAuxData.SnapLineNonAlloc)) as MethodInfo;

        private static MethodInfo ReplacementSnap => replacementSnap ??= AccessTools.Method(
            typeof(BeltDeterminePreviewsPatch), nameof(SnapWithVerticalProfile));

        [HarmonyPrefix]
        private static void Prefix(BuildTool_Path __instance)
        {
            BeltRoutingState.Generating = false;
            BeltRoutingState.ActiveRoute = false;
            BeltRoutingState.SteepPreviewIndices.Clear();
        }

        [HarmonyPostfix]
        private static void Postfix(BuildTool_Path __instance)
        {
            try
            {
                if (BeltRoutingState.Generating && BeltRoutingState.ActiveRoute)
                {
                    BeltRoutingState.GeneratedPreviewCount = __instance.buildPreviews?.Count ?? __instance.pathPointCount;
                }
                BeltRoutingState.Generating = false;
            }
            catch (Exception ex) { Log.Debug("Belt preview postfix: " + ex.Message); }
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var codes = new List<CodeInstruction>(instructions);
            MethodInfo snap = NativeSnap;
            MethodInfo replacement = ReplacementSnap;
            if (snap == null || replacement == null)
            {
                if (!transpilerFailed) Log.Warning("Vertical belt transpiler: SnapLineNonAlloc signature not found; vanilla routing retained.");
                transpilerFailed = true;
                return codes;
            }

            int replaced = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(snap))
                {
                    // The original arguments are already on the stack immediately before the
                    // call. Append ldarg.0 (the current BuildTool_Path) as the last adapter arg.
                    // Move branch labels/exception blocks to the inserted instruction so any
                    // branch that targeted the call also executes the new argument load.
                    var loadTool = new CodeInstruction(OpCodes.Ldarg_0);
                    loadTool.labels.AddRange(codes[i].labels);
                    loadTool.blocks.AddRange(codes[i].blocks);
                    codes[i].labels.Clear();
                    codes[i].blocks.Clear();
                    codes.Insert(i, loadTool);
                    codes[i + 1].operand = replacement;
                    codes[i + 1].opcode = OpCodes.Call;
                    i++;
                    replaced++;
                }
            }

            if (replaced == 0 && !transpilerFailed)
            {
                Log.Warning("Vertical belt transpiler: no path-sampling call matched. This game version may use a new signature; vanilla routing retained.");
                transpilerFailed = true;
                return codes;
            }
            if (replaced > 1) Log.Debug("Vertical belt transpiler replaced " + replaced + " sampling calls.");
            return codes;
        }

        public static int SnapWithVerticalProfile(PlanetAuxData aux, Vector3 begin, Vector3 end, int path,
            bool geodesic, bool beginFlat, Vector3[] snaps, bool forceVertical, ref float maxGridSlope,
            bool useOldPath, BuildTool_Path tool)
        {
            bool active = BeltRoutingState.ShouldRoute(tool, begin, end, forceVertical);
            if (!active)
            {
                return aux.SnapLineNonAlloc(begin, end, path, geodesic, beginFlat, snaps, forceVertical,
                    ref maxGridSlope, useOldPath);
            }

            // Sample the horizontal baseline at the TARGET altitude. The first point is moved back
            // to the start ground radius only for direction/clearance calculations; the vertical
            // samples connect the real start to this elevated native grid path.
            Vector3 horizontalEnd = end;
            Vector3 elevatedBegin = begin.normalized * end.magnitude;
            float nativeSlope = 0f;
            int count;
            try
            {
                count = aux.SnapLineNonAlloc(elevatedBegin, horizontalEnd, path, geodesic, true, snaps, false,
                    ref nativeSlope, useOldPath);
            }
            catch (Exception ex)
            {
                Log.Debug("Horizontal belt sampling failed; using native route: " + ex.Message);
                return aux.SnapLineNonAlloc(begin, end, path, geodesic, beginFlat, snaps, forceVertical,
                    ref maxGridSlope, useOldPath);
            }

            if (count < 2 || count > snaps.Length - 8)
            {
                return aux.SnapLineNonAlloc(begin, end, path, geodesic, beginFlat, snaps, forceVertical,
                    ref maxGridSlope, useOldPath);
            }

            var horizontal = new List<RoutePoint>(count);
            for (int i = 0; i < count; i++) horizontal.Add(BeltRoutingState.ToRoute(snaps[i]));
            horizontal[0] = BeltRoutingState.ToRoute(elevatedBegin);
            horizontal[count - 1] = BeltRoutingState.ToRoute(horizontalEnd);

            double rise = end.magnitude - begin.magnitude;
            int subdivisions = BeltRoutingMath.HeightSubdivisions(rise, Plugin.Config.VerticalSegmentLength.Value);
            var plan = BeltRoutingMath.ApplyVerticalProfile(horizontal,
                BeltRoutingState.ToRoute(begin), BeltRoutingState.ToRoute(end), snaps.Length, subdivisions,
                horizontalAlreadyAtTargetHeight: true);

            if (plan.UsedFallback || plan.Points.Count < 2 || plan.Points.Count > snaps.Length - 2)
            {
                Log.Debug("Vertical profile fallback: " + plan.FallbackReason);
                return aux.SnapLineNonAlloc(begin, end, path, geodesic, beginFlat, snaps, forceVertical,
                    ref maxGridSlope, useOldPath);
            }

            int written = 0;
            var vertical = new List<Vector3>(plan.VerticalPointCount);
            foreach (var p in plan.Points)
            {
                if (written >= snaps.Length - 1) break;
                var unityPoint = BeltRoutingState.ToUnity(p);
                if (written < plan.VerticalPointCount) vertical.Add(unityPoint);
                snaps[written++] = unityPoint;
            }
            snaps[0] = begin;
            snaps[written - 1] = end;
            maxGridSlope = Mathf.Max(maxGridSlope, Mathf.Abs((float)rise) / Mathf.Max(1f, (float)plan.HorizontalLength));
            BeltRoutingState.BeginRoute(tool, written, vertical);
            BeltRoutingState.Generating = true;
            Log.Debug("Vertical-first route: " + written + " points, rise=" + rise.ToString("0.00") +
                      ", horizontal=" + plan.HorizontalLength.ToString("0.0"));
            return written;
        }
    }

    /// <summary>
    /// Removes only TooSteep conditions on previews produced by our own sampler. The original
    /// method still performs all other checks and builds cursor/error text.
    /// </summary>
    [HarmonyPatch(typeof(BuildTool_Path), nameof(BuildTool_Path.CheckBuildConditions))]
    internal static class BeltConditionsPatch
    {
        private static void Prefix(BuildTool_Path __instance)
        {
            BeltRoutingState.EndFrame();
        }

        private static void Postfix(BuildTool_Path __instance, ref bool __result)
        {
            // Native condition aggregation has already run. SphericalSlopeRatio is intercepted
            // by the transpiler below, so no second material/collision pass is needed here.
            BeltRoutingState.EndFrame();
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> SlopeTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            MethodInfo slope = AccessTools.Method(typeof(Maths), nameof(Maths.SphericalSlopeRatio)) as MethodInfo;
            MethodInfo safeSlope = AccessTools.Method(typeof(BeltConditionsPatch), nameof(GeneratedRouteSlope)) as MethodInfo;
            if (slope == null || safeSlope == null) return codes;
            int replaced = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(slope))
                {
                    codes[i].operand = safeSlope;
                    replaced++;
                }
            }
            if (replaced == 0) Log.Debug("No spherical slope calls found in this game version.");
            return codes;
        }

        public static float GeneratedRouteSlope(Vector3 a, Vector3 b)
        {
            float slope = Maths.SphericalSlopeRatio(a, b);
            if (!Plugin.Config.RelaxSlopeForGeneratedRoute.Value || !BeltRoutingState.ActiveRoute) return slope;
            // The generated radial rise is intentionally steep. Returning zero for all slope-based
            // joint tests in this pass prevents false TooSteep/TooBendToLift on the internal tower;
            // endpoint connections are separately validated by the original port/collision code.
            if (BeltRoutingState.IsInternalVerticalPoint(a) || BeltRoutingState.IsInternalVerticalPoint(b)) return 0f;
            return slope;
        }
    }

    [HarmonyPatch(typeof(BuildTool_Path), "_OnClose")]
    internal static class BeltToolClosePatch
    {
        private static void Postfix()
        {
            BeltRoutingState.ActiveRoute = false;
            BeltRoutingState.Generating = false;
            BeltRoutingState.CurrentTool = null;
            BeltRoutingState.SteepPreviewIndices.Clear();
        }
    }
}
