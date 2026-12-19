using System;
using Game.Gameplay;
using NUnit.Framework;
using Limit = Game.Gameplay.CinemaStack.Limit;

namespace Game.Tests.EditMode
{
    public sealed class B6506Tests
    {
        // WORKING_VALUE: synthetic pallet and chairs, mm and g.
        private static (CargoFit.Verdict Status, CinemaStack.Result? Stack) Run(
            CargoFit.Feature? declared, long gross = 40000, long height = 1200)
            => CinemaStack.Calculate(declared, "K-1", 800, 100, 20000, 5000, 100, gross, height);

        [TestCase(40000, 1200, 4, 1200, 40000, Limit.Height | Limit.Gross)]
        [TestCase(41000, 1250, 4, 1200, 40000, Limit.Height | Limit.Gross)]
        [TestCase(39999, 1200, 3, 1100, 35000, Limit.Gross)]
        [TestCase(40000, 1199, 3, 1100, 35000, Limit.Height)]
        [TestCase(25000, 900, 1, 900, 25000, Limit.Height | Limit.Gross)]
        [TestCase(24999, 900, 0, 100, 20000, Limit.Gross)]
        [TestCase(25000, 899, 0, 100, 20000, Limit.Height)]
        [TestCase(1, 1, 0, 100, 20000, Limit.Height | Limit.Gross)]
        public void Capacity(int gross, int height, int count, int mm, int grams, Limit blocked)
        {
            const CargoFit.Feature declared = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
            var result = Run(declared, gross, height);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var stack = result.Stack.Value;
            Assert.AreEqual("K-1", stack.Id);
            Assert.AreEqual(count, stack.Count);
            Assert.AreEqual(count > 0, stack.Feasible);
            Assert.AreEqual(mm, stack.HeightMm);
            Assert.AreEqual(grams, stack.GrossG);
            Assert.AreEqual(blocked, stack.NextBlockedBy);
            Assert.AreEqual(result, Run(declared, gross, height));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void Blocked(int? features, CargoFit.Verdict expected)
        {
            var result = Run((CargoFit.Feature?)features);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Stack.HasValue);
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase(" K")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() =>
                CinemaStack.Calculate(CargoFit.Feature.Pallets, id, 1, 1, 1, 1, 1, 2, 2));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void InvalidDimension(int bad)
        {
            for (int i = 0; i < 7; i++)
            {
                var v = new[] { 800, 100, 20000, 5000, 100, 40000, 1200 };
                v[i] = bad;
                Assert.Throws<ArgumentOutOfRangeException>(() => CinemaStack.Calculate(
                    CargoFit.Feature.Pallets, "K", v[0], v[1], v[2], v[3], v[4], v[5], v[6]));
            }
        }

        [Test]
        public void ExtremeValues()
        {
            const long m = long.MaxValue;
            var full = CinemaStack.Calculate(CargoFit.Feature.Pallets, "K", 1, 1, 1, 1, 1, m, m);
            Assert.AreEqual(m - 1, full.Stack.Value.Count);
            Assert.AreEqual(m, full.Stack.Value.HeightMm);
            Assert.AreEqual(m, full.Stack.Value.GrossG);
            Assert.AreEqual(Limit.Height | Limit.Gross, full.Stack.Value.NextBlockedBy);
            var empty = CinemaStack.Calculate(CargoFit.Feature.Pallets, "K", m, m, m, m, m, m, m);
            Assert.AreEqual(0, empty.Stack.Value.Count);
            Assert.AreEqual(Limit.Height | Limit.Gross, empty.Stack.Value.NextBlockedBy);
        }
    }
}
