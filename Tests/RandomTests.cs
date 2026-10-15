using NUnit.Framework;

namespace CodeWriter.ExpressionParser.Tests
{
    public class RandomTests
    {
        [Test]
        public void Random_EqualBounds_ReturnsBound()
        {
            var parser = new VariantExpressionParser();
            Assert.AreEqual(5f, parser.Compile("RANDOM(5, 5)", null, false).Invoke().AsSingle);
        }

        [Test]
        public void Random_StaysInRange()
        {
            var expr = new VariantExpressionParser().Compile("RANDOM(0, 360)", null, false);
            for (var i = 0; i < 1000; ++i)
            {
                var value = expr.Invoke().AsSingle;
                Assert.That(value, Is.InRange(0f, 360f));
            }
        }

        [Test]
        [TestCase(0f, ExpectedResult = 10f)]
        [TestCase(1f, ExpectedResult = 20f)]
        public float Random_UsesInjectedSource(float t)
        {
            var parser = new VariantExpressionParser(new FixedRandomSource(t));
            return parser.Compile("RANDOM(10, 20)", null, false).Invoke().AsSingle;
        }

        private class FixedRandomSource : IRandomSource
        {
            private readonly float _t;

            public FixedRandomSource(float t) => _t = t;

            public float Range(float minInclusive, float maxInclusive) => minInclusive + (maxInclusive - minInclusive) * _t;
            public int Range(int minInclusive, int maxExclusive) => minInclusive;
        }
    }
}
