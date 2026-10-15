using System;

namespace CodeWriter.ExpressionParser
{
    // Engine-free equivalents of the UnityEngine.Mathf members used by the parsers. Results match Mathf exactly.
    internal static class MathCompat
    {
        public const float Deg2Rad = (float)Math.PI * 2f / 360f;
        public const float Rad2Deg = 1f / Deg2Rad;

        public static bool Approximately(float a, float b) =>
            Math.Abs(b - a) < Math.Max(1E-06f * Math.Max(Math.Abs(a), Math.Abs(b)), float.Epsilon * 8);

        // Like Mathf.Sign, returns 1 for zero.
        public static float Sign(float value) => value >= 0f ? 1f : -1f;
    }
}
