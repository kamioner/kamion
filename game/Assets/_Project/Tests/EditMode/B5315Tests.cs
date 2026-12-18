using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomFreight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic amounts, masses and distances.
    public class B5315Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AggregatesBeforeRoundingAndAwardsLargestRemainder()
        {
            var result = Split(Pallets, 7, new[]
            {
                new Load("1", "A", 2, 2), new Load("2", "B", 1, 3),
                new Load("3", "A", 1, 1), new Load("4", "C", 2, 1)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Allocated, result.Status);
            var s = result.Shares;
            Assert.AreEqual(3, s.Count);
            Assert.AreEqual(4L, s["A"]);
            Assert.AreEqual(2L, s["B"]);
            Assert.AreEqual(1L, s["C"]);
            Assert.AreEqual(7L, s["A"] + s["B"] + s["C"]);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReorderingInput()
        {
            var loads = new[] { new Load("x", "a", 1, 2), new Load("X", "Z", 2, 1) };
            for (int i = 0; i < 2; i++)
            {
                var s = Split(Pallets, 1, loads).Shares;
                Assert.AreEqual(1L, s["Z"]);
                Assert.AreEqual(0L, s["a"]);
                Assert.AreEqual("x", loads[0].Id);
                Assert.AreEqual("X", loads[1].Id);
            }
        }

        [Test]
        public void ZeroWorkStaysInReport()
        {
            var loads = new[] { new Load("1", "A", 0, 3), new Load("2", "B", 3, 0),
                new Load("3", "C", 1, 1) };
            var s = Split(Pallets, 7, loads).Shares;
            Assert.AreEqual(0L, s["A"]);
            Assert.AreEqual(0L, s["B"]);
            Assert.AreEqual(7L, s["C"]);
            Assert.AreEqual(0L, Split(Pallets, 0, loads).Shares["C"]);
        }

        [Test]
        public void FullRangeProductsAndSumStayExact()
        {
            const long m = long.MaxValue;
            var s = Split(Pallets, m, new[] { new Load("1", "A", m, m),
                new Load("2", "B", m, m), new Load("3", "B", m, m) }).Shares;
            Assert.AreEqual(m / 3, s["A"]);
            Assert.AreEqual(m - m / 3, s["B"]);
        }

        [Test]
        public void NoBasisIsInfeasible()
        {
            Reject(Outcome.NoBasis, 1, new Load[0]);
            Reject(Outcome.NoBasis, 1, new[] { new Load("1", "A", 1, 0) });
        }

        [Test]
        public void InvalidDefinitionsReturnNoPartialShares()
        {
            var valid = new Load("1", "A", 1, 1);
            Reject(Outcome.InvalidData, -1, new[] { valid });
            Reject(Outcome.InvalidData, 1, null);
            foreach (var bad in new[] { default(Load), new Load(" ", "A", 1, 1),
                new Load("2", null, 1, 1), new Load("2", " A", 1, 1),
                new Load("1", "B", 1, 1), new Load("2", "B", -1, 1),
                new Load("2", "B", 1, -1) })
                Reject(Outcome.InvalidData, 1, new[] { valid, bad });
        }

        private static void Reject(Outcome expected, long cost, Load[] loads)
        {
            var result = Split(Pallets, cost, loads);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Shares);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Block(null, CargoFit.Verdict.Unknown);
            Block((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Block(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void Block(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Split(declared, -1, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Shares);
        }
    }
}

