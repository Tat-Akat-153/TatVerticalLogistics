using System;

namespace TatVerticalLogistics
{
    /// <summary>The three routing shapes that can be selected with Tab.</summary>
    public enum BeltRouteMode
    {
        Ramp = 0,
        VerticalThenHorizontal = 1,
        HorizontalThenVertical = 2
    }

    /// <summary>Automatic default for a new belt drag.</summary>
    public enum DefaultBeltRouteMode
    {
        AutoLong = 0,
        VerticalThenHorizontal = 1,
        HorizontalThenVertical = 2,
        Ramp = 3,
        Disabled = 4
    }

    /// <summary>
    /// Pure decisions for belt routing. This file is linked directly into the unit-test project.
    /// </summary>
    public static class BeltRoutingPolicy
    {
        public const int SlopeLimitTechId = 1711;
        public const float DefaultHeightThreshold = 0.35f;
        public const float DefaultLongDistanceThreshold = 24f;
        public const float MinimumLongDistanceThreshold = 4f;
        public const float MaximumLongDistanceThreshold = 256f;

        public static bool IsUnlocked(bool savedVerticalFlag, bool techUnlocked)
        {
            // The saved flag covers old saves and sandbox unlocks; the tech query remains useful
            // if another mod unlocks or resets the technology without replaying its effects.
            return savedVerticalFlag || techUnlocked;
        }

        public static bool ShouldEngage(bool featureEnabled, bool isBelt, bool unlocked,
            float heightDifference, float heightThreshold, bool manualOverride)
        {
            if (!featureEnabled || !isBelt || !unlocked || manualOverride) return false;
            float threshold = Math.Max(0.01f, heightThreshold);
            return Math.Abs(heightDifference) >= threshold;
        }

        public static bool HasMeaningfulHeightDifference(float heightDifference, float heightThreshold)
        {
            return Math.Abs(heightDifference) >= Math.Max(0.01f, heightThreshold);
        }

        public static bool IsNewDrag(int commandStage, int previousStage, bool hasPrevious,
            bool startChanged)
        {
            if (!hasPrevious) return true;
            if (commandStage == 0 && previousStage != 0) return true;
            if (commandStage == 1 && previousStage != 1) return true;
            return commandStage == 1 && startChanged;
        }

        public static BeltRouteMode NextMode(BeltRouteMode mode)
        {
            switch (mode)
            {
                case BeltRouteMode.Ramp:
                    return BeltRouteMode.VerticalThenHorizontal;
                case BeltRouteMode.VerticalThenHorizontal:
                    return BeltRouteMode.HorizontalThenVertical;
                default:
                    return BeltRouteMode.Ramp;
            }
        }

        public static BeltRouteMode ResolveDefault(DefaultBeltRouteMode defaultMode,
            float horizontalDistance, float longDistanceThreshold)
        {
            switch (defaultMode)
            {
                case DefaultBeltRouteMode.VerticalThenHorizontal:
                    return BeltRouteMode.VerticalThenHorizontal;
                case DefaultBeltRouteMode.HorizontalThenVertical:
                    return BeltRouteMode.HorizontalThenVertical;
                case DefaultBeltRouteMode.Ramp:
                case DefaultBeltRouteMode.Disabled:
                    return BeltRouteMode.Ramp;
                case DefaultBeltRouteMode.AutoLong:
                default:
                    float threshold = Math.Max(MinimumLongDistanceThreshold,
                        Math.Min(MaximumLongDistanceThreshold, longDistanceThreshold));
                    return horizontalDistance >= threshold
                        ? BeltRouteMode.HorizontalThenVertical
                        : BeltRouteMode.VerticalThenHorizontal;
            }
        }

        public static bool IsAutomaticEnabled(DefaultBeltRouteMode defaultMode)
        {
            return defaultMode != DefaultBeltRouteMode.Disabled;
        }

        public static BeltRouteMode UpdateAutoLong(ref bool horizontalLastEngaged,
            float routeLength, float longDistanceThreshold)
        {
            float threshold = Math.Max(MinimumLongDistanceThreshold,
                Math.Min(MaximumLongDistanceThreshold, longDistanceThreshold));
            if (horizontalLastEngaged || routeLength >= threshold)
            {
                horizontalLastEngaged = true;
                return BeltRouteMode.HorizontalThenVertical;
            }
            return BeltRouteMode.VerticalThenHorizontal;
        }

        public static bool UsesNativeVerticalSolver(BeltRouteMode mode)
        {
            return mode == BeltRouteMode.VerticalThenHorizontal ||
                   mode == BeltRouteMode.HorizontalThenVertical;
        }

        public static string ModeId(BeltRouteMode mode)
        {
            switch (mode)
            {
                case BeltRouteMode.VerticalThenHorizontal:
                    return "vertical-first";
                case BeltRouteMode.HorizontalThenVertical:
                    return "horizontal-first";
                default:
                    return "ramp";
            }
        }
    }
}
