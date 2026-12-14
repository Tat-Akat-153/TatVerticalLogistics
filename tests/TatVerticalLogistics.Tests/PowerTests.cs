using System;
using Xunit;

namespace TatVerticalLogistics.Tests
{
    public class PowerTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(59, 1)]
        [InlineData(60, 1)]
        [InlineData(61, 2)]
        [InlineData(60000000, 1000000)]
        [InlineData(1000000000000, 16666666667)]
        public void WattsConvertToIntegerGameTicks(long watts, long expected)
        {
            Assert.Equal(expected, PowerMath.WattsToJoulesPerTick(watts));
        }

        [Fact]
        public void ConversionNeverOverflowsAtHardLimit()
        {
            long jpt = PowerMath.WattsToJoulesPerTick(PowerMath.HardMaxWatts);
            Assert.True(jpt <= long.MaxValue / 60);
            Assert.True(jpt > 0);
            Assert.InRange(PowerMath.JoulesPerTickToWatts(jpt), PowerMath.HardMaxWatts - 60, PowerMath.HardMaxWatts);
        }

        [Theory]
        [InlineData(0, "0 W")]
        [InlineData(60, "60 W")]
        [InlineData(999, "999 W")]
        [InlineData(1000, "1.00 kW")]
        [InlineData(1_500_000, "1.50 MW")]
        [InlineData(1_000_000_000, "1.00 GW")]
        [InlineData(1_000_000_000_000, "1.00 TW")]
        public void FormattingIsReadable(long watts, string expected)
        {
            Assert.Equal(expected, PowerMath.FormatWatts(watts));
        }

        [Fact]
        public void LogScaleRoundTripsAcrossNineOrdersOfMagnitude()
        {
            long min = 60, max = 1_000_000_000_000;
            for (int i = 0; i <= 100; i++)
            {
                double p = i / 100d;
                long watts = PowerMath.FromLogPosition(p, min, max);
                double back = PowerMath.LogPosition(watts, min, max);
                Assert.InRange(back, Math.Max(0, p - 0.025), Math.Min(1, p + 0.025));
            }
        }

        [Fact]
        public void ZeroPositionMeansOffAndFullPositionMeansMax()
        {
            Assert.Equal(0, PowerMath.FromLogPosition(0, 60, 1_000_000));
            Assert.Equal(1_000_000, PowerMath.FromLogPosition(1, 60, 1_000_000));
        }

        [Fact]
        public void StepButtonsRemainMonotonicAndClamped()
        {
            long max = 1_000_000;
            long value = 0;
            for (int i = 0; i < 100; i++)
            {
                long next = PowerMath.StepWatts(value, 1, max);
                Assert.True(next >= value);
                Assert.InRange(next, 0, max);
                value = next;
            }
            Assert.Equal(max, value);
            for (int i = 0; i < 200; i++)
            {
                long next = PowerMath.StepWatts(value, -1, max);
                Assert.True(next <= value);
                Assert.InRange(next, 0, max);
                value = next;
            }
            Assert.Equal(0, value);
        }

        [Fact]
        public void ClampHandlesInvalidConfigurationOrder()
        {
            Assert.Equal(100, PowerMath.ClampWatts(1000, 500, 100));
            Assert.Equal(0, PowerMath.ClampWatts(-100, 0, 100));
        }
    }
}
