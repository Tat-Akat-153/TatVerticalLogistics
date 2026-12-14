using System.Collections.Generic;
using UnityEngine;

namespace TatVerticalLogistics.Patches
{
    internal static class BeltRoutingState
    {
        [System.ThreadStatic] private static bool generating;
        [System.ThreadStatic] private static bool activeRoute;
        [System.ThreadStatic] private static int generatedPreviewCount;
        [System.ThreadStatic] private static float generatedAtTime;
        [System.ThreadStatic] private static readonly HashSet<int> steepPreviewIndices = new HashSet<int>();
        [System.ThreadStatic] private static List<Vector3> verticalPoints = new List<Vector3>();
        [System.ThreadStatic] private static BuildTool_Path currentTool;

        public static bool Generating { get => generating; set => generating = value; }
        public static bool ActiveRoute { get => activeRoute; set => activeRoute = value; }
        public static int GeneratedPreviewCount { get => generatedPreviewCount; set => generatedPreviewCount = value; }
        public static float GeneratedAtTime { get => generatedAtTime; set => generatedAtTime = value; }
        public static HashSet<int> SteepPreviewIndices => steepPreviewIndices;
        public static BuildTool_Path CurrentTool { get => currentTool; set => currentTool = value; }

        public static bool Unlocked
        {
            get
            {
                if (Plugin.Config.AllowBeforeUnlock.Value) return true;
                var history = GameMain.history ?? GameMain.data?.history;
                if (history == null) return false;
                if (!Plugin.Config.RequireSuperMagneticField.Value) return true;
                if (history.beltVerticalConstruction) return true;
                try { return history.TechUnlocked(1711); }
                catch { return false; }
            }
        }

        public static bool ShouldRoute(BuildTool_Path tool, Vector3 begin, Vector3 end, bool forceVertical)
        {
            if (tool == null || Plugin.Config == null || !Plugin.Config.VerticalFirst.Value || !Unlocked) return false;
            if (forceVertical) return false; // native near-vertical mode has its own solver
            if (!tool.handPrefabDesc?.isBelt ?? true) return false;
            float rise = end.magnitude - begin.magnitude;
            if (Mathf.Abs(rise) < 0.35f) return false;
            return true;
        }

        public static void BeginRoute(BuildTool_Path tool, int previewCount, List<Vector3> vertical)
        {
            currentTool = tool;
            activeRoute = true;
            generatedPreviewCount = previewCount;
            generatedAtTime = Time.realtimeSinceStartup;
            steepPreviewIndices.Clear();
            verticalPoints = vertical ?? new List<Vector3>();
        }

        public static bool IsInternalVerticalPoint(Vector3 p)
        {
            if (verticalPoints == null) return false;
            for (int i = 0; i < verticalPoints.Count; i++)
                if ((verticalPoints[i] - p).sqrMagnitude < 0.0025f) return true;
            return false;
        }

        public static void EndFrame()
        {
            if (Time.realtimeSinceStartup - generatedAtTime > 0.5f)
            {
                activeRoute = false;
                steepPreviewIndices.Clear();
                verticalPoints.Clear();
            }
        }

        public static bool IsGeneratedPreview(BuildTool_Path tool, int index)
        {
            return activeRoute && currentTool == tool && index >= 0 && index < generatedPreviewCount;
        }

        public static RoutePoint ToRoute(Vector3 v) => new RoutePoint(v.x, v.y, v.z);
        public static Vector3 ToUnity(RoutePoint p) => new Vector3((float)p.X, (float)p.Y, (float)p.Z);
    }
}
