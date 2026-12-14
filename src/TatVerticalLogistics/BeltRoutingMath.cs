using System;
using System.Collections.Generic;

namespace TatVerticalLogistics
{
    public readonly struct RoutePoint : IEquatable<RoutePoint>
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public RoutePoint(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public double DistanceTo(RoutePoint other)
        {
            double dx = X - other.X, dy = Y - other.Y, dz = Z - other.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public double Radius => Math.Sqrt(X * X + Y * Y + Z * Z);

        public RoutePoint WithRadius(double radius)
        {
            double r = Radius;
            if (r < 1e-8) return new RoutePoint(0, radius, 0);
            double k = radius / r;
            return new RoutePoint(X * k, Y * k, Z * k);
        }

        public RoutePoint Lerp(RoutePoint b, double t)
        {
            return new RoutePoint(X + (b.X - X) * t, Y + (b.Y - Y) * t, Z + (b.Z - Z) * t);
        }

        public bool Equals(RoutePoint other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);
        }

        public override bool Equals(object obj) => obj is RoutePoint other && Equals(other);
        public override int GetHashCode()
        {
            unchecked { return (X.GetHashCode() * 397 ^ Y.GetHashCode()) * 397 ^ Z.GetHashCode(); }
        }
    }

    public sealed class RoutePlan
    {
        public List<RoutePoint> Points { get; } = new List<RoutePoint>();
        public bool VerticalFirst;
        public int VerticalPointCount;
        public double VerticalRise;
        public double HorizontalLength;
        public string FallbackReason;
        public bool UsedFallback => Points.Count == 0;
    }

    /// <summary>
    /// Geometry-only planning. The Unity adapter converts these points and lets the game
    /// perform its normal grid snap, port connection and collision validation.
    /// </summary>
    public static class BeltRoutingMath
    {
        public const double HeightStep = 4d / 3d;
        public const double MinHeightDelta = 0.35d;
        public const double ShortHorizontalDistance = 2.4d;
        public const double ClearanceFromPort = 0.85d;

        public static double AltitudeToRadius(double planetRadius, int altitude)
        {
            return planetRadius + 0.2d + altitude * HeightStep;
        }

        public static double HeightDifference(RoutePoint a, RoutePoint b)
        {
            return b.Radius - a.Radius;
        }

        public static bool ShouldUseVerticalFirst(RoutePoint begin, RoutePoint end, bool enabled,
            bool connectedToBuilding, bool forceMode, out double rise)
        {
            rise = HeightDifference(begin, end);
            if (!enabled) return false;
            if (Math.Abs(rise) < MinHeightDelta) return false;
            if (connectedToBuilding && !forceMode && HorizontalDistance(begin, end) < ShortHorizontalDistance) return false;
            return true;
        }

        public static double HorizontalDistance(RoutePoint a, RoutePoint b)
        {
            double r = Math.Max(a.Radius, b.Radius);
            if (r < 1e-6) return 0;
            double dot = (a.X * b.X + a.Y * b.Y + a.Z * b.Z) / (a.Radius * b.Radius);
            double angle = Math.Acos(Math.Max(-1d, Math.Min(1d, dot)));
            return r * angle;
        }

        /// <summary>
        /// Inserts a radial rise near the beginning, then a level transfer towards the end.
        /// Existing horizontal path points are supplied by the caller after native sampling.
        /// </summary>
        public static RoutePlan ApplyVerticalProfile(IList<RoutePoint> horizontal, RoutePoint begin,
            RoutePoint end, int maxPoints, int heightSubdivisions, bool addEndTransition = false,
            bool horizontalAlreadyAtTargetHeight = false)
        {
            var plan = new RoutePlan();
            if (horizontal == null || horizontal.Count < 2 || maxPoints < 8)
            {
                plan.FallbackReason = "native-path-unavailable";
                return plan;
            }

            double rise = HeightDifference(begin, end);
            if (Math.Abs(rise) < MinHeightDelta)
            {
                plan.FallbackReason = "no-height-difference";
                return plan;
            }

            double targetRadius = end.Radius;
            int steps = Math.Max(1, heightSubdivisions);
            int capacity = maxPoints - 8;
            if (capacity < 4)
            {
                plan.FallbackReason = "path-capacity";
                return plan;
            }

            var result = plan.Points;
            result.Add(begin);
            RoutePoint first = horizontal.Count > 1 ? horizontal[1] : end;
            RoutePoint lateralDirectionPoint = first;
            double horizontalLength = 0;
            for (int i = 1; i < horizontal.Count; i++) horizontalLength += horizontal[i - 1].DistanceTo(horizontal[i]);
            plan.HorizontalLength = horizontalLength;

            // Move clear of the starting port before changing altitude. For a free start this
            // is still only a short lead-in, so the overwhelming majority of the rise is vertical.
            RoutePoint riseDirection = first;
            if (HorizontalDistance(begin, lateralDirectionPoint) > 0.01) riseDirection = lateralDirectionPoint;
            RoutePoint topAtGroundDirection = riseDirection.WithRadius(begin.Radius);
            if (HorizontalDistance(begin, topAtGroundDirection) > ClearanceFromPort && horizontal.Count > 1)
            {
                topAtGroundDirection = begin.Lerp(first, Math.Min(1d, ClearanceFromPort / Math.Max(0.001d, begin.DistanceTo(first))));
            }

            // Keep the original first horizontal point only when it is genuinely away from the port.
            if (result.Count < capacity && HorizontalDistance(begin, topAtGroundDirection) > 0.12)
                result.Add(topAtGroundDirection);

            for (int i = 1; i <= steps; i++)
            {
                double radius = begin.Radius + rise * i / steps;
                RoutePoint p = topAtGroundDirection.WithRadius(radius);
                if (CanAdd(result, p, capacity)) result.Add(p);
            }

            plan.VerticalPointCount = result.Count;

            // Lift the native terrain/grid-following route by the same radial delta, preserving
            // its undulation and turns instead of flattening every point onto one sphere.
            int firstHorizontalIndex = 1;
            int horizontalCount = horizontal.Count - firstHorizontalIndex;
            int reservedEnd = 1;
            int available = Math.Max(1, capacity - result.Count - reservedEnd);
            int stride = Math.Max(1, (int)Math.Ceiling(horizontalCount / (double)available));
            for (int i = firstHorizontalIndex; i < horizontal.Count - 1; i += stride)
            {
                RoutePoint source = horizontal[i];
                double liftedRadius = horizontalAlreadyAtTargetHeight ? source.Radius : source.Radius + rise;
                RoutePoint projected = source.WithRadius(liftedRadius);
                if (CanAdd(result, projected, capacity - 1)) result.Add(projected);
            }
            if (result.Count < capacity) result.Add(end);

            // Remove consecutive duplicates while preserving corners.
            var cleaned = new List<RoutePoint>(result.Count);
            foreach (var p in result)
            {
                if (cleaned.Count == 0 || cleaned[cleaned.Count - 1].DistanceTo(p) > 0.035)
                    cleaned.Add(p);
            }
            if (cleaned.Count > 2 && cleaned[0].DistanceTo(cleaned[1]) < 0.08) cleaned.RemoveAt(1);
            if (cleaned.Count > 2 && cleaned[cleaned.Count - 1].DistanceTo(cleaned[cleaned.Count - 2]) < 0.08)
                cleaned.RemoveAt(cleaned.Count - 2);

            plan.Points.Clear();
            plan.Points.AddRange(cleaned);
            plan.VerticalFirst = true;
            plan.VerticalRise = rise;
            return plan;
        }

        private static bool CanAdd(List<RoutePoint> points, RoutePoint p, int capacity)
        {
            if (points.Count >= capacity) return false;
            return points.Count == 0 || points[points.Count - 1].DistanceTo(p) > 0.025;
        }

        public static int HeightSubdivisions(double rise, double maxSegmentLength)
        {
            if (maxSegmentLength < 0.35) maxSegmentLength = 0.35;
            return Math.Max(1, Math.Min(48, (int)Math.Ceiling(Math.Abs(rise) / maxSegmentLength)));
        }

        public static bool IsSteepSegment(RoutePoint a, RoutePoint b, double threshold = 0.8)
        {
            double horizontal = HorizontalDistance(a, b);
            double vertical = Math.Abs(b.Radius - a.Radius);
            if (horizontal < 0.001) return vertical > 0.001;
            return vertical / horizontal > threshold;
        }
    }
}
