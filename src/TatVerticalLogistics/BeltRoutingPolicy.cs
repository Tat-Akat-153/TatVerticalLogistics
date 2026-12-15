using System;

namespace TatVerticalLogistics
{
    /// <summary>
    /// Pure decisions for engaging the game's native forceVertical belt solver.
    /// </summary>
    public static class BeltRoutingPolicy
    {
        public const int SlopeLimitTechId = 1711;
        public const float DefaultHeightThreshold = 0.35f;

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

        public static bool IsNewDrag(int commandStage, int previousStage, bool hasPrevious,
            bool startChanged)
        {
            if (!hasPrevious) return true;
            if (commandStage == 0 && previousStage != 0) return true;
            if (commandStage == 1 && previousStage != 1) return true;
            return commandStage == 1 && startChanged;
        }

        public static bool ManualTookOver(bool tabPressed, bool forceFieldChanged,
            bool alreadyManual)
        {
            return alreadyManual || tabPressed || forceFieldChanged;
        }
    }
}
