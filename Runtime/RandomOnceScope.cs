using System;
using System.Threading;

namespace CodeWriter.ExpressionParser
{
    // Seed for RANDOM_ONCE. Inside a scope, each RANDOM_ONCE call returns a value that depends only on the seed and
    // the call. The same seed gives the same values on every evaluation. Outside a scope RANDOM_ONCE is RANDOM.
    public static class RandomOnceScope
    {
        [ThreadStatic] private static bool _active;
        [ThreadStatic] private static uint _seed;

        private static int _lastSite;

        public static Scope Begin(uint seed)
        {
            var scope = new Scope(_active, _seed);
            _active = true;
            _seed = seed;
            return scope;
        }

        internal static int NextSite() => Interlocked.Increment(ref _lastSite);

        internal static bool TryGetFraction(int site, out float fraction)
        {
            if (!_active)
            {
                fraction = 0;
                return false;
            }

            // 24 high bits of the hash: 2^24 steps, both ends included.
            fraction = (Hash(_seed ^ Hash((uint)site)) >> 8) / 16777215f;
            return true;
        }

        // lowbias32 by Chris Wellons.
        private static uint Hash(uint x)
        {
            x ^= x >> 16;
            x *= 0x7feb352d;
            x ^= x >> 15;
            x *= 0x846ca68b;
            x ^= x >> 16;
            return x;
        }

        // Restores the outer scope, so scopes can nest.
        public readonly struct Scope : IDisposable
        {
            private readonly bool _wasActive;
            private readonly uint _previousSeed;

            internal Scope(bool wasActive, uint previousSeed)
            {
                _wasActive = wasActive;
                _previousSeed = previousSeed;
            }

            public void Dispose()
            {
                _active = _wasActive;
                _seed = _previousSeed;
            }
        }
    }
}
