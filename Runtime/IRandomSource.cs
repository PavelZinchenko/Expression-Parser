using System;

namespace CodeWriter.ExpressionParser
{
    // Random numbers for RANDOM and RANDOM_INT. Ranges follow UnityEngine.Random.Range.
    public interface IRandomSource
    {
        // Both ends are included.
        float Range(float minInclusive, float maxInclusive);

        // The upper end is excluded. Returns min when min == max.
        int Range(int minInclusive, int maxExclusive);
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        public static readonly SystemRandomSource Shared = new SystemRandomSource();

        private readonly Random _random;

        public SystemRandomSource() : this(new Random()) {}
        public SystemRandomSource(Random random) => _random = random;

        public float Range(float minInclusive, float maxInclusive)
        {
            // NextDouble() never returns 1, so the 2^24 + 1 steps make the upper end reachable.
            var t = (float)(_random.Next(16777217) / 16777216.0);
            return minInclusive + (maxInclusive - minInclusive) * t;
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (minInclusive == maxExclusive) return minInclusive;
            if (minInclusive < maxExclusive) return _random.Next(minInclusive, maxExclusive);
            return _random.Next(maxExclusive + 1, minInclusive + 1);
        }
    }
}
