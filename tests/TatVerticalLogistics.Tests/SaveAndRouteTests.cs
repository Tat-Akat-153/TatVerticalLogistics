using Xunit;

namespace TatVerticalLogistics.Tests
{
    public class BeltRoutingPolicyTests
    {
        [Fact]
        public void SlopeUnlockAcceptsSavedFlagOrTechnology()
        {
            Assert.True(BeltRoutingPolicy.IsUnlocked(true, false));
            Assert.True(BeltRoutingPolicy.IsUnlocked(false, true));
            Assert.False(BeltRoutingPolicy.IsUnlocked(false, false));
            Assert.Equal(1711, BeltRoutingPolicy.SlopeLimitTechId);
        }

        [Fact]
        public void EligibilityRequiresAllConditionsAndHeightDifference()
        {
            Assert.True(BeltRoutingPolicy.ShouldEngage(true, true, true, 4f, 0.35f, false));
            Assert.True(BeltRoutingPolicy.ShouldEngage(true, true, true, -4f, 0.35f, false));
            Assert.False(BeltRoutingPolicy.ShouldEngage(false, true, true, 4f, 0.35f, false));
            Assert.False(BeltRoutingPolicy.ShouldEngage(true, false, true, 4f, 0.35f, false));
            Assert.False(BeltRoutingPolicy.ShouldEngage(true, true, false, 4f, 0.35f, false));
            Assert.False(BeltRoutingPolicy.ShouldEngage(true, true, true, 0.1f, 0.35f, false));
            Assert.False(BeltRoutingPolicy.ShouldEngage(true, true, true, 4f, 0.35f, true));
        }

        [Fact]
        public void ThresholdCannotBeZeroOrNegative()
        {
            Assert.True(BeltRoutingPolicy.ShouldEngage(true, true, true, 0.011f, 0f, false));
            Assert.False(BeltRoutingPolicy.ShouldEngage(true, true, true, 0f, -5f, false));
        }

        [Fact]
        public void NewDragIsDetectedWithoutResettingEveryFrame()
        {
            Assert.True(BeltRoutingPolicy.IsNewDrag(0, -1, false, false));
            Assert.True(BeltRoutingPolicy.IsNewDrag(1, 0, true, false));
            Assert.False(BeltRoutingPolicy.IsNewDrag(1, 1, true, false));
            Assert.True(BeltRoutingPolicy.IsNewDrag(1, 1, true, true));
            Assert.True(BeltRoutingPolicy.IsNewDrag(0, 1, true, false));
        }

        [Fact]
        public void ManualControlLatchesForCurrentDrag()
        {
            Assert.True(BeltRoutingPolicy.ManualTookOver(true, false, false));
            Assert.True(BeltRoutingPolicy.ManualTookOver(false, true, false));
            Assert.True(BeltRoutingPolicy.ManualTookOver(false, false, true));
            Assert.False(BeltRoutingPolicy.ManualTookOver(false, false, false));
        }
    }
}
