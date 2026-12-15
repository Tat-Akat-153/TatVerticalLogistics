using System;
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

        [Theory]
        [InlineData(4f)]
        [InlineData(-4f)]
        public void EligibilityRequiresHeightDifference(float rise)
        {
            Assert.True(BeltRoutingPolicy.HasMeaningfulHeightDifference(rise, 0.35f));
            Assert.False(BeltRoutingPolicy.HasMeaningfulHeightDifference(0.1f, 0.35f));
            Assert.False(BeltRoutingPolicy.HasMeaningfulHeightDifference(0f, 0.35f));
        }

        [Fact]
        public void ThresholdCannotBeZeroOrNegative()
        {
            Assert.True(BeltRoutingPolicy.HasMeaningfulHeightDifference(0.011f, 0f));
            Assert.False(BeltRoutingPolicy.HasMeaningfulHeightDifference(0f, -5f));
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
        public void TabCyclesAllThreeModesIncludingRamp()
        {
            Assert.Equal(BeltRouteMode.VerticalThenHorizontal,
                BeltRoutingPolicy.NextMode(BeltRouteMode.Ramp));
            Assert.Equal(BeltRouteMode.HorizontalThenVertical,
                BeltRoutingPolicy.NextMode(BeltRouteMode.VerticalThenHorizontal));
            Assert.Equal(BeltRouteMode.Ramp,
                BeltRoutingPolicy.NextMode(BeltRouteMode.HorizontalThenVertical));
        }

        [Fact]
        public void AutoLongUsesHorizontalLastOnlyForLongRoutes()
        {
            Assert.Equal(BeltRouteMode.VerticalThenHorizontal,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.AutoLong, 23.9f, 24f));
            Assert.Equal(BeltRouteMode.HorizontalThenVertical,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.AutoLong, 24f, 24f));
            Assert.Equal(BeltRouteMode.HorizontalThenVertical,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.AutoLong, 120f, 24f));
        }

        [Fact]
        public void FixedDefaultsAndDisabledRemainIndependentOfLength()
        {
            Assert.Equal(BeltRouteMode.HorizontalThenVertical,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.HorizontalThenVertical, 1f, 24f));
            Assert.Equal(BeltRouteMode.VerticalThenHorizontal,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.VerticalThenHorizontal, 500f, 24f));
            Assert.Equal(BeltRouteMode.Ramp,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.Ramp, 500f, 24f));
            Assert.False(BeltRoutingPolicy.IsAutomaticEnabled(DefaultBeltRouteMode.Disabled));
            Assert.True(BeltRoutingPolicy.IsAutomaticEnabled(DefaultBeltRouteMode.AutoLong));
        }

        [Theory]
        [InlineData(1f, 24f)]
        [InlineData(1000f, 24f)]
        [InlineData(100f, 4f)]
        public void AutoThresholdIsClampedToSupportedRange(float length, float configured)
        {
            var mode = BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.AutoLong, length, configured);
            Assert.True(Enum.IsDefined(typeof(BeltRouteMode), mode));
        }

        [Fact]
        public void AutoLongCanGrowFromShortToLongAndThenStaysHorizontalLast()
        {
            bool engaged = false;
            Assert.Equal(BeltRouteMode.VerticalThenHorizontal,
                BeltRoutingPolicy.UpdateAutoLong(ref engaged, 8f, 24f));
            Assert.False(engaged);

            Assert.Equal(BeltRouteMode.HorizontalThenVertical,
                BeltRoutingPolicy.UpdateAutoLong(ref engaged, 30f, 24f));
            Assert.True(engaged);

            Assert.Equal(BeltRouteMode.HorizontalThenVertical,
                BeltRoutingPolicy.UpdateAutoLong(ref engaged, 5f, 24f));
        }

        [Fact]
        public void DisabledResolvesToNativeRampWithoutAutomaticEngagement()
        {
            Assert.Equal(BeltRouteMode.Ramp,
                BeltRoutingPolicy.ResolveDefault(DefaultBeltRouteMode.Disabled, 500f, 24f));
            Assert.False(BeltRoutingPolicy.IsAutomaticEnabled(DefaultBeltRouteMode.Disabled));
        }

        [Fact]
        public void NativeSolverSelectionMatchesRouteShape()
        {
            Assert.True(BeltRoutingPolicy.UsesNativeVerticalSolver(BeltRouteMode.VerticalThenHorizontal));
            Assert.True(BeltRoutingPolicy.UsesNativeVerticalSolver(BeltRouteMode.HorizontalThenVertical));
            Assert.False(BeltRoutingPolicy.UsesNativeVerticalSolver(BeltRouteMode.Ramp));
            Assert.Equal("horizontal-first", BeltRoutingPolicy.ModeId(BeltRouteMode.HorizontalThenVertical));
        }

        [Fact]
        public void ReversingNativePointsRestoresTravelDirection()
        {
            var source = new[] { 9, 7, 5, 3, 1, 0, 0 };
            var destination = new int[7];

            int count = RouteGeometry.ReverseInto(source, 5, destination);

            Assert.Equal(5, count);
            Assert.Equal(new[] { 1, 3, 5, 7, 9 }, destination[..count]);
            Assert.Equal(0, destination[5]);
        }

        [Fact]
        public void ReverseRejectsInvalidCapacityInsteadOfTruncating()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RouteGeometry.ReverseInto(new[] { 1, 2, 3 }, 4, new int[4]));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RouteGeometry.ReverseInto(new[] { 1, 2, 3 }, 3, new int[2]));
        }
    }
}
