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

    /// <summary>
    /// Pure decisions for belt routing. This file is linked directly into the unit-test project.
    /// </summary>
    public static class BeltRoutingPolicy
    {
        public const int SlopeLimitTechId = 1711;
        public const BeltRouteMode InitialRememberedMode = BeltRouteMode.Ramp;

        public static bool IsUnlocked(bool savedVerticalFlag, bool techUnlocked)
        {
            // The saved flag covers old saves and sandbox unlocks; the tech query remains useful
            // if another mod unlocks or resets the technology without replaying its effects.
            return savedVerticalFlag || techUnlocked;
        }

        public static bool IsNewDrag(int commandStage, int previousStage, bool hasPrevious,
            bool startChanged)
        {
            if (!hasPrevious) return true;
            if (commandStage == 0 && previousStage != 0) return true;
            if (commandStage == 1 && previousStage != 1) return true;
            return commandStage == 1 && startChanged;
        }

        public static BeltRouteMode Normalize(BeltRouteMode mode)
        {
            return Enum.IsDefined(typeof(BeltRouteMode), mode)
                ? mode
                : InitialRememberedMode;
        }

        public static BeltRouteMode NextMode(BeltRouteMode mode)
        {
            switch (Normalize(mode))
            {
                case BeltRouteMode.Ramp:
                    return BeltRouteMode.VerticalThenHorizontal;
                case BeltRouteMode.VerticalThenHorizontal:
                    return BeltRouteMode.HorizontalThenVertical;
                default:
                    return BeltRouteMode.Ramp;
            }
        }

        public static bool UsesNativeVerticalSolver(BeltRouteMode mode)
        {
            return Normalize(mode) != BeltRouteMode.Ramp;
        }

        public static string ModeId(BeltRouteMode mode)
        {
            switch (Normalize(mode))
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

    /// <summary>
    /// Single authoritative in-memory route selection. BepInEx config persists the remembered
    /// value, while an active drag keeps its own mode until the next segment or Tab press.
    /// </summary>
    public sealed class RouteModeMemory
    {
        public BeltRouteMode Remembered { get; private set; }

        public RouteModeMemory(BeltRouteMode initial)
        {
            Remembered = BeltRoutingPolicy.Normalize(initial);
        }

        public BeltRouteMode StartDrag()
        {
            return Remembered;
        }

        public BeltRouteMode Cycle(BeltRouteMode current)
        {
            var next = BeltRoutingPolicy.NextMode(current);
            Remembered = next;
            return next;
        }

        public void Remember(BeltRouteMode mode)
        {
            Remembered = BeltRoutingPolicy.Normalize(mode);
        }
    }
}
