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

        [Test]
        public void RandomInt_CanBeCalled()
        {
            var parser = new VariantExpressionParser(new FixedRandomSource(0f));
            Assert.AreEqual(3, parser.Compile("RANDOM_INT(3, 7)", null, false).Invoke().AsInt);
        }

        [Test]
        public void ExternalFunction_WithUnderscore_CanBeCalled()
        {
            var context = new ExpressionContext<Variant>(null, null,
                name => name == "MY_FUNC" ? new ConstantFunction(42) : null);
            var parser = new VariantExpressionParser();
            Assert.AreEqual(42, parser.Compile("MY_FUNC(1)", context, false).Invoke().AsInt);
        }

        [Test]
        public void RandomOnce_OutsideScope_IsRandom()
        {
            var parser = new VariantExpressionParser(new FixedRandomSource(0.25f));
            Assert.AreEqual(12.5f, parser.Compile("RANDOM_ONCE(10, 20)", null, false).Invoke().AsSingle);
        }

        [Test]
        public void RandomOnce_InScope_RepeatsAndStaysInRange()
        {
            var expr = new VariantExpressionParser().Compile("RANDOM_ONCE(30, 60)", null, false);
            for (var seed = 0u; seed < 100; ++seed)
            {
                float first;
                using (RandomOnceScope.Begin(seed))
                    first = expr.Invoke().AsSingle;

                Assert.That(first, Is.InRange(30f, 60f));
                using (RandomOnceScope.Begin(seed))
                {
                    Assert.AreEqual(first, expr.Invoke().AsSingle);
                    Assert.AreEqual(first, expr.Invoke().AsSingle);
                }
            }
        }

        [Test]
        public void RandomOnce_DependsOnSeed()
        {
            var expr = new VariantExpressionParser().Compile("RANDOM_ONCE(0, 1)", null, false);
            var values = new System.Collections.Generic.HashSet<float>();
            for (var seed = 0u; seed < 100; ++seed)
            {
                using (RandomOnceScope.Begin(seed))
                    values.Add(expr.Invoke().AsSingle);
            }

            Assert.Greater(values.Count, 95);
        }

        [Test]
        public void RandomOnce_CallsAreIndependent()
        {
            var expr = new VariantExpressionParser().Compile("RANDOM_ONCE(0, 1) - RANDOM_ONCE(0, 1)", null, false);
            using (RandomOnceScope.Begin(7))
                Assert.AreNotEqual(0f, expr.Invoke().AsSingle);
        }

        // Two devices compile formulas in different orders: the same text must give the same values.
        [Test]
        public void RandomOnce_DoesNotDependOnCompileOrder()
        {
            var parser = new VariantExpressionParser();
            var first = parser.Compile("RANDOM_ONCE(0, 1)", null, false);
            parser.Compile("RANDOM_ONCE(0, 1) + RANDOM_ONCE(0, 1)", null, false);
            var second = new VariantExpressionParser().Compile("RANDOM_ONCE(0, 1)", null, false);
            using (RandomOnceScope.Begin(7))
                Assert.AreEqual(first.Invoke().AsSingle, second.Invoke().AsSingle);
        }

        // Formulas that share a seed (a bullet's X and Y) take their own formula number.
        [Test]
        public void RandomOnce_FormulaNumberSeparatesFormulas()
        {
            var expr = new VariantExpressionParser().Compile("RANDOM_ONCE(0, 1)", null, false);
            float x, y, again;
            using (RandomOnceScope.Begin(7, 0)) x = expr.Invoke().AsSingle;
            using (RandomOnceScope.Begin(7, 1)) y = expr.Invoke().AsSingle;
            using (RandomOnceScope.Begin(7, 0)) again = expr.Invoke().AsSingle;
            Assert.AreNotEqual(x, y);
            Assert.AreEqual(x, again);
        }

        [Test]
        public void RandomSourceScope_ReplacesTheParserSource()
        {
            var parser = new VariantExpressionParser(new FixedRandomSource(0f));
            var random = parser.Compile("RANDOM(10, 20)", null, false);
            var once = parser.Compile("RANDOM_ONCE(10, 20)", null, false);
            using (RandomSourceScope.Begin(new FixedRandomSource(1f)))
            {
                Assert.AreEqual(20f, random.Invoke().AsSingle);
                Assert.AreEqual(20f, once.Invoke().AsSingle);
                using (RandomSourceScope.Begin(new FixedRandomSource(0.5f)))
                    Assert.AreEqual(15f, random.Invoke().AsSingle);
                Assert.AreEqual(20f, random.Invoke().AsSingle);
            }
            Assert.AreEqual(10f, random.Invoke().AsSingle);
        }

        // A changing IF branch must not shift the value of a later call.
        [Test]
        public void RandomOnce_DoesNotDependOnCallOrder()
        {
            var context = new ExpressionContext<Variant>();
            var t = 0f;
            context.RegisterVariable("t", () => t);
            var expr = new VariantExpressionParser().Compile(
                "IF(t < 1, 0, RANDOM_ONCE(0, 1)) + RANDOM_ONCE(10, 20)", context, false);
            using (RandomOnceScope.Begin(3))
            {
                var before = expr.Invoke().AsSingle;
                t = 2f;
                var after = expr.Invoke().AsSingle;
                Assert.That(after - before, Is.InRange(0f, 1f));
                t = 0f;
                Assert.AreEqual(before, expr.Invoke().AsSingle);
            }
        }

        [Test]
        public void RandomOnce_NestedScopeRestoresOuter()
        {
            var expr = new VariantExpressionParser().Compile("RANDOM_ONCE(0, 1)", null, false);
            using (RandomOnceScope.Begin(1))
            {
                var outer = expr.Invoke().AsSingle;
                using (RandomOnceScope.Begin(2)) {}
                Assert.AreEqual(outer, expr.Invoke().AsSingle);
            }
        }

        [Test]
        [TestCase(5, 10)]
        [TestCase(10, 5)]
        [TestCase(-3, 4)]
        public void RandomOnce_Int_ExcludesUpperEnd(int min, int max)
        {
            var expr = new IntExpressionParser().Compile($"RANDOM_ONCE({min}, {max})", null, false);
            for (var seed = 0u; seed < 1000; ++seed)
            {
                using (RandomOnceScope.Begin(seed))
                {
                    var value = expr.Invoke();
                    Assert.AreNotEqual(max, value);
                    Assert.That(value, Is.InRange(System.Math.Min(min, max), System.Math.Max(min, max)));
                }
            }
        }

        private class ConstantFunction : IFunction<Variant>
        {
            private readonly Variant _value;

            public ConstantFunction(Variant value) => _value = value;

            public int ArgumentCount => 1;
            public Expression<Variant> Invoke(System.Collections.Generic.List<Expression<Variant>> arguments) => () => _value;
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
