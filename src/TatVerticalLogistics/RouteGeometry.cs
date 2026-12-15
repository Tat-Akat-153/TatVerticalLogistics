using System;

namespace TatVerticalLogistics
{
    /// <summary>Small, testable operations around the native sampler's point array.</summary>
    public static class RouteGeometry
    {
        public static int ReverseInto<T>(T[] source, int count, T[] destination)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (count < 2 || count > source.Length || count > destination.Length)
                throw new ArgumentOutOfRangeException(nameof(count));

            for (int i = 0; i < count; i++)
                destination[i] = source[count - 1 - i];
            return count;
        }
    }
}
