using System;

namespace CodeWriter.ExpressionParser
{
    // Replaces the parser's random source on this thread: RANDOM, RANDOM_INT, and RANDOM_ONCE outside a
    // RandomOnceScope draw from the scope's source. A deterministic simulation passes its own seeded source.
    public static class RandomSourceScope
    {
        [ThreadStatic] private static IRandomSource _current;

        public static Scope Begin(IRandomSource source)
        {
            var scope = new Scope(_current);
            _current = source ?? throw new ArgumentNullException(nameof(source));
            return scope;
        }

        // The source of the innermost scope, or the parser's own.
        internal static IRandomSource Select(IRandomSource own) => _current ?? own;

        // Restores the outer scope, so scopes can nest.
        public readonly struct Scope : IDisposable
        {
            private readonly IRandomSource _previous;

            internal Scope(IRandomSource previous) => _previous = previous;

            public void Dispose() => _current = _previous;
        }
    }
}
