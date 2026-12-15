using System;
using Xunit;

namespace TatVerticalLogistics.Tests
{
    public class BeltRoutingPolicyTests
    {
        [Fact]
        public void SlopeUnlockTechIdRemainsStable()
        {
            Assert.Equal(1711, BeltRoutingPolicy.SlopeLimitTechId);
            Assert.True(BeltRoutingPolicy.IsUnlocked(true, false));
            Assert.True(BeltRoutingPolicy.IsUnlocked(false, true));
            Assert.False(BeltRoutingPolicy.IsUnlocked(false, false));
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
        public void InvalidRememberedValueFallsBackToRamp()
        {
            Assert.Equal(BeltRouteMode.Ramp, BeltRoutingPolicy.Normalize((BeltRouteMode)99));
            Assert.Equal(BeltRouteMode.Ramp, BeltRoutingPolicy.Normalize(BeltRouteMode.Ramp));
        }

        [Fact]
        public void MemoryStartsAtRamp()
        {
            var memory = new RouteModeMemory(BeltRoutingPolicy.InitialRememberedMode);
            Assert.Equal(BeltRouteMode.Ramp, memory.Remembered);
            Assert.Equal(BeltRouteMode.Ramp, memory.StartDrag());
        }

        [Theory]
        [InlineData(BeltRouteMode.VerticalThenHorizontal)]
        [InlineData(BeltRouteMode.HorizontalThenVertical)]
        [InlineData(BeltRouteMode.Ramp)]
        public void TabSelectionIsUsedByTheNextDrag(BeltRouteMode selected)
        {
            var memory = new RouteModeMemory(BeltRouteMode.Ramp);
            memory.Remember(selected);

            Assert.Equal(selected, memory.StartDrag());
            Assert.Equal(selected, memory.StartDrag());
        }

        [Fact]
        public void EveryCycledModeIsRememberedAcrossDragsAndToolResets()
        {
            var memory = new RouteModeMemory(BeltRouteMode.Ramp);

            var vertical = memory.Cycle(memory.StartDrag());
            Assert.Equal(BeltRouteMode.VerticalThenHorizontal, vertical);
            Assert.Equal(vertical, memory.Remembered);
            Assert.Equal(vertical, memory.StartDrag());

            var horizontalLast = memory.Cycle(memory.StartDrag());
            Assert.Equal(BeltRouteMode.HorizontalThenVertical, horizontalLast);
            Assert.Equal(horizontalLast, memory.Remembered);
            Assert.Equal(horizontalLast, memory.StartDrag());

            var ramp = memory.Cycle(memory.StartDrag());
            Assert.Equal(BeltRouteMode.Ramp, ramp);
            Assert.Equal(ramp, memory.Remembered);
            Assert.Equal(ramp, memory.StartDrag());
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
