using Game.Gameplay;
using NUnit.Framework;
using Outcome = Game.Gameplay.GritBlendOrder.Outcome;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B3505Tests
    {
        [TestCase(4, 6, 10, 10, 5, Outcome.Success, 2, 3)]
        [TestCase(4, 6, 10, 20, 19, Outcome.Success, 6, 9)]
        [TestCase(4, 6, 5, 30, 50, Outcome.Success, 4, 6)]
        [TestCase(4, 6, 30, 10, 50, Outcome.Success, 6, 9)]
        [TestCase(4, 6, 10, 10, 4, Outcome.NoSolution, 0, 0)]
        [TestCase(4, 6, 1, 10, 5, Outcome.NoSolution, 0, 0)]
        [TestCase(4, 6, 10, 0, 5, Outcome.NoSolution, 0, 0)]
        [TestCase(1, 1, 1, 1, 0, Outcome.NoSolution, 0, 0)]
        [TestCase(long.MaxValue, 1, 1, 1, long.MaxValue, Outcome.NoSolution, 0, 0)]
        [TestCase(long.MaxValue, long.MaxValue, long.MaxValue, long.MaxValue, long.MaxValue, Outcome.Success, long.MaxValue / 2, long.MaxValue / 2)]
        [TestCase(0, 1, 1, 1, 2, Outcome.InvalidInput, 0, 0)]
        [TestCase(1, -1, 1, 1, 2, Outcome.InvalidInput, 0, 0)]
        [TestCase(1, 0, 1, 1, 2, Outcome.InvalidInput, 0, 0)]
        [TestCase(1, 1, -1, 1, 2, Outcome.InvalidInput, 0, 0)]
        [TestCase(1, 1, 1, -1, 2, Outcome.InvalidInput, 0, 0)]
        [TestCase(1, 1, 1, 1, -1, Outcome.InvalidInput, 0, 0)]
        public void Blend(long a, long b, long stockA, long stockB, long limit,
            Outcome expected, long first, long second)
        {
            var result = GritBlendOrder.Plan(Feature.LooseBulk | Feature.Pallets,
                "A", "a", a, b, stockA, stockB, limit);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(first, result.FirstKg);
            Assert.AreEqual(second, result.SecondKg);
        }

        [TestCase(null, "B")]
        [TestCase("A", " ")]
        [TestCase("A", "A")]
        public void InvalidBins(string first, string second)
        {
            var result = GritBlendOrder.Plan(Feature.LooseBulk, first, second, 1, 1, 2, 2, 4);
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L), result);
        }

        [Test]
        public void FitPrecedesInvalidRatio()
        {
            Assert.AreEqual((Outcome.Unknown, 0L, 0L),
                GritBlendOrder.Plan(null, "A", "B", 0, 0, 1, 1, 2));
            Assert.AreEqual((Outcome.Incompatible, 0L, 0L),
                GritBlendOrder.Plan(Feature.None, "A", "B", 0, 0, 1, 1, 2));
        }
    }
}
