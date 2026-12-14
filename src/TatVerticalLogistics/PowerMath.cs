using System;
using System.Globalization;

namespace TatVerticalLogistics
{
    /// <summary>
    /// Pure integer/decimal power conversion. The game simulation runs at 60 ticks per second.
    /// </summary>
    public static class PowerMath
    {
        public const int TicksPerSecond = 60;
        public const long MinNonZeroJoulesPerTick = 1;
        public const long DefaultMaxWatts = 1_000_000_000_000L;
        public const long HardMaxWatts = 3_600_000_000_000_000L; // long.MaxValue / 60, rounded down.

        public static long WattsToJoulesPerTick(long watts)
        {
            if (watts <= 0) return 0;
            if (watts >= HardMaxWatts) return HardMaxWatts / TicksPerSecond;
            return Math.Max(MinNonZeroJoulesPerTick, (watts + TicksPerSecond - 1) / TicksPerSecond);
        }

        public static long JoulesPerTickToWatts(long joulesPerTick)
        {
            if (joulesPerTick <= 0) return 0;
            if (joulesPerTick > long.MaxValue / TicksPerSecond) return long.MaxValue;
            return joulesPerTick * TicksPerSecond;
        }

        public static long ClampWatts(long watts, long min, long max)
        {
            if (max < 0) max = 0;
            if (min < 0) min = 0;
            if (min > max) min = max;
            if (watts < min) return min;
            if (watts > max) return max;
            return watts;
        }

        public static double LogPosition(long watts, long min, long max)
        {
            min = Math.Max(1, min);
            max = Math.Max(min, max);
            watts = ClampWatts(watts, 0, max);
            if (watts <= 0) return 0;
            if (max == min) return 1;
            double t = (Math.Log(Math.Max(min, watts)) - Math.Log(min)) /
                       (Math.Log(max) - Math.Log(min));
            return Math.Max(0.0001, Math.Min(1.0, t));
        }

        public static long FromLogPosition(double position, long min, long max)
        {
            min = Math.Max(1, min);
            max = Math.Max(min, max);
            if (position <= 0.00001) return 0;
            position = Math.Max(0, Math.Min(1, position));
            double log = Math.Exp(Math.Log(min) + (Math.Log(max) - Math.Log(min)) * position);
            if (double.IsNaN(log) || double.IsInfinity(log)) return max;
            decimal value = (decimal)Math.Round(log, MidpointRounding.AwayFromZero);
            if (value > max) return max;
            if (value < min) return min;
            return (long)value;
        }

        public static long StepWatts(long watts, int direction, long max)
        {
            if (direction == 0) return watts;
            if (watts <= 0) return direction > 0 ? 60 : 0;
            double factor = direction > 0 ? 1.25 : 0.8;
            long candidate;
            try
            {
                candidate = checked((long)Math.Round(watts * factor, MidpointRounding.AwayFromZero));
            }
            catch (OverflowException)
            {
                return direction > 0 ? max : watts;
            }
            if (direction > 0 && candidate <= watts) candidate = watts + 60;
            if (direction < 0 && candidate >= watts) candidate = watts - 60;
            return ClampWatts(candidate, 0, max);
        }

        public static string FormatWatts(long watts)
        {
            if (watts <= 0) return "0 W";
            string[] units = { "W", "kW", "MW", "GW", "TW", "PW" };
            double value = watts;
            int unit = 0;
            while (value >= 1000d && unit < units.Length - 1)
            {
                value /= 1000d;
                unit++;
            }
            if (unit == 0) return watts.ToString("N0", CultureInfo.InvariantCulture) + " W";
            string format = value >= 100 ? "0" : value >= 10 ? "0.0" : "0.00";
            return value.ToString(format, CultureInfo.InvariantCulture) + " " + units[unit];
        }

        public static string FormatJoulesPerTick(long jpt)
        {
            return jpt.ToString("N0", CultureInfo.InvariantCulture) + " J/t";
        }
    }
}
