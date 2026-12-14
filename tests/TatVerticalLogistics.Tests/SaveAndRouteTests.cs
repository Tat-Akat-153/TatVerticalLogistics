using System;
using System.IO;
using System.Linq;
using Xunit;

namespace TatVerticalLogistics.Tests
{
    public class SaveAndRouteTests
    {
        [Fact]
        public void PowerRegistryRoundTripsMultiplePlanetsAndEntities()
        {
            var power = new PowerRegistry();
            power.Configure(1_000_000, 1_000_000_000_000);
            power.Set(1, 10, 0);
            power.Set(1, 11, 60);
            power.Set(2, 10, 1_500_000);
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) power.Export(w);
            ms.Position = 0;
            var loaded = new PowerRegistry();
            loaded.Configure(1_000_000, 1_000_000_000_000);
            using (var r = new BinaryReader(ms, System.Text.Encoding.UTF8, true)) loaded.Import(r);
            Assert.Equal(3, loaded.Count);
            Assert.Equal(0, loaded.Get(1, 10));
            Assert.Equal(60, loaded.Get(1, 11));
            Assert.Equal(1_500_000, loaded.Get(2, 10));
        }

        [Fact]
        public void SaveImportRejectsWrongMagicWithoutMutatingToGarbage()
        {
            var power = new PowerRegistry();
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) w.Write(0x12345678);
            ms.Position = 0;
            using var r = new BinaryReader(ms, System.Text.Encoding.UTF8, true);
            Assert.Throws<InvalidDataException>(() => power.Import(r));
        }

        [Fact]
        public void PruneOnlyRemovesDeadEntitiesOnSpecifiedPlanet()
        {
            var p = new PowerRegistry();
            p.Set(1, 1, 1000); p.Set(1, 2, 2000); p.Set(2, 1, 3000);
            p.PrunePlanet(1, id => id == 2);
            Assert.False(p.TryGet(1, 1, out _));
            Assert.True(p.TryGet(1, 2, out _));
            Assert.True(p.TryGet(2, 1, out _));
        }

        [Fact]
        public void PendingSettingsAreAppliedOnce()
        {
            var p = new PowerRegistry();
            p.SetPending(7, 42, 123456);
            Assert.True(p.TakePending(7, 42, out long value));
            Assert.Equal(123456, value);
            Assert.False(p.TakePending(7, 42, out _));
        }

        [Fact]
        public void VerticalProfileRisesBeforeLongHorizontalSection()
        {
            const double radius = 6_371_000;
            var begin = new RoutePoint(radius, 0, 0);
            var end = new RoutePoint(radius, 200, 0).WithRadius(radius + 40);
            var horizontal = Enumerable.Range(0, 21).Select(i =>
                new RoutePoint(radius + 40, i * 10.0, 0)).ToList();
            horizontal[0] = begin.WithRadius(radius + 40); // elevated start direction
            var plan = BeltRoutingMath.ApplyVerticalProfile(horizontal, begin, end, 512, 20,
                horizontalAlreadyAtTargetHeight: true);

            Assert.False(plan.UsedFallback);
            Assert.True(plan.VerticalFirst);
            Assert.True(plan.VerticalRise > 39 && plan.VerticalRise < 41);
            Assert.True(plan.Points.Count > 20);
            int firstTargetHeight = plan.Points.FindIndex(p => p.Radius >= radius + 39.5);
            Assert.True(firstTargetHeight > 1 && firstTargetHeight < plan.Points.Count - 15,
                "Height should be reached before the long horizontal tail.");
            Assert.True(plan.Points.Skip(firstTargetHeight).All(p => Math.Abs(p.Radius - (radius + 40)) < 0.05));
            Assert.Equal(end.X, plan.Points[^1].X, 3);
        }

        [Fact]
        public void VeryLongRouteKeepsHorizontalIntermediatePointsWithinCapacity()
        {
            const double r = 1_000_000;
            var begin = new RoutePoint(r, 0, 0);
            var end = new RoutePoint(r, 5000, 0).WithRadius(r + 20);
            var horizontal = Enumerable.Range(0, 5001).Select(i => new RoutePoint(r, i, 0).WithRadius(r + 20)).ToList();
            horizontal[0] = begin.WithRadius(r + 20);
            var plan = BeltRoutingMath.ApplyVerticalProfile(horizontal, begin, end, 128, 20,
                horizontalAlreadyAtTargetHeight: true);
            Assert.False(plan.UsedFallback);
            Assert.InRange(plan.Points.Count, 2, 126);
            int firstTarget = plan.Points.FindIndex(p => p.Radius >= r + 19.5);
            Assert.True(firstTarget < 30);
            Assert.True(plan.Points.Count - firstTarget > 20, "Long horizontal tail was not preserved.");
            Assert.Equal(end.Y, plan.Points[^1].Y, 3);
            for (int i = firstTarget + 1; i < plan.Points.Count; i++)
                Assert.InRange(plan.Points[i].Radius, r + 19.9, r + 20.1);
        }

        [Fact]
        public void FlatRouteFallsBack()
        {
            const double r = 1000;
            var a = new RoutePoint(r, 0, 0);
            var b = new RoutePoint(r, 10, 0);
            var horizontal = new[] { a, b };
            var plan = BeltRoutingMath.ApplyVerticalProfile(horizontal, a, b, 128, 4);
            Assert.True(plan.UsedFallback);
            Assert.Equal("no-height-difference", plan.FallbackReason);
        }

        [Fact]
        public void InsufficientPointCapacityFallsBack()
        {
            var a = new RoutePoint(1000, 0, 0);
            var b = new RoutePoint(1020, 100, 0);
            var horizontal = new[] { a, b.WithRadius(1000) };
            var plan = BeltRoutingMath.ApplyVerticalProfile(horizontal, a, b, 8, 4);
            Assert.True(plan.UsedFallback);
        }

        [Fact]
        public void HeightSubdivisionIsBounded()
        {
            Assert.InRange(BeltRoutingMath.HeightSubdivisions(0.1, 1), 1, 48);
            Assert.Equal(48, BeltRoutingMath.HeightSubdivisions(1000, 0.35));
            Assert.Equal(10, BeltRoutingMath.HeightSubdivisions(10, 1));
        }
    }
}
