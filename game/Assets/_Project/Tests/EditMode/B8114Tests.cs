using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardGradeCredit;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample contracts and receipt quantities.
    public class B8114Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void MixedGradesKeepRejectionSeparateAndRepeat()
        {
            var prices = new (string, long?)[] { ("z", 70), ("A", 150) };
            var receipts = new[] { ("z", 2), ("A", 3), ("z", 1) };
            for (int i = 0; i < 2; i++)
            {
                var outcome = Calculate(Pallets | Feature.Refrigeration, 8, 100, prices, receipts, 2);
                Assert.AreEqual(Verdict.Compatible, outcome.Fit);
                Assert.AreEqual(Issue.None, outcome.Error);
                var result = outcome.Result;
                Assert.AreEqual(6, result.Accepted);
                Assert.AreEqual(2, result.Rejected);
                Assert.AreEqual(600L, result.AcceptedContractGr);
                Assert.AreEqual(90L, result.GradeCreditGr);
                Assert.AreEqual(510L, result.PayableGr);
                Assert.AreEqual(200L, result.RejectedContractGr);
                Assert.AreEqual(("z", 2), receipts[0]);
                Assert.AreEqual(("z", (long?)70), prices[0]);
            }
        }

        [Test]
        public void EntireShipmentRejectedNeedsNoPrices()
        {
            var result = Calculate(Pallets, 2, 100, new (string, long?)[0], new (string, int)[0], 2).Result;
            Assert.AreEqual(0L, result.PayableGr);
            Assert.AreEqual(0L, result.GradeCreditGr);
            Assert.AreEqual(200L, result.RejectedContractGr);
        }

        [Test]
        public void ZeroRateAtMaximumContract()
        {
            var result = Calculate(Pallets, 1, long.MaxValue, new (string, long?)[] { ("a", 0) },
                new[] { ("a", 1) }, 0).Result;
            Assert.AreEqual(long.MaxValue, result.GradeCreditGr);
            Assert.AreEqual(0L, result.PayableGr);
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(9, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        public void FitPrecedesValidation(int flags, Verdict expected)
        {
            Feature? declared = flags == -1 ? (Feature?)null : (Feature)flags;
            var outcome = Calculate(declared, 0, -1, null, null, -1);
            Assert.AreEqual(expected, outcome.Fit);
            Assert.AreEqual(Issue.None, outcome.Error);
            Assert.IsNull(outcome.Result);
        }

        [TestCase(2, 1, 0, Issue.CountMismatch)]
        [TestCase(1, 2, 0, Issue.CountMismatch)]
        [TestCase(int.MaxValue, int.MaxValue, 1, Issue.CountMismatch)]
        [TestCase(0, 1, 0, Issue.InvalidData)]
        [TestCase(1, 0, 1, Issue.InvalidData)]
        [TestCase(1, 2, -1, Issue.InvalidData)]
        [TestCase(2, 2, 0, Issue.Overflow)]
        public void Quantities(int shipped, int units, int rejected, Issue expected)
        {
            CheckFailure(expected, Calculate(Pallets, shipped, long.MaxValue,
                new (string, long?)[] { ("a", 10) }, new[] { ("a", units) }, rejected));
        }

        [TestCase("a", null, Issue.MissingPrice)]
        [TestCase("a", -1L, Issue.InvalidData)]
        [TestCase("A", 10L, Issue.InvalidData)]
        [TestCase(" ", 10L, Issue.InvalidData)]
        public void Rates(string id, long? rate, Issue expected)
        {
            CheckFailure(expected, Calculate(Pallets, 1, 10, new[] { (id, rate) }, new[] { ("a", 1) }, 0));
        }

        [Test]
        public void InvalidDefinitionsAndInputs()
        {
            var receipts = new[] { ("a", 1) };
            var prices = new (string, long?)[] { ("a", 5) };
            CheckFailure(Issue.InvalidData, Calculate(Pallets, 1, 10,
                new[] { prices[0], prices[0] }, receipts, 0));
            CheckFailure(Issue.InvalidData, Calculate(Pallets, 1, -1, prices, receipts, 0));
            CheckFailure(Issue.InvalidData, Calculate(Pallets, 1, 10, null, receipts, 0));
            CheckFailure(Issue.InvalidData, Calculate(Pallets, 1, 10, prices, null, 0));
        }

        private static void CheckFailure(Issue expected, (Verdict Fit, Issue Error, Settlement Result) outcome)
        {
            Assert.AreEqual(Verdict.Compatible, outcome.Fit);
            Assert.AreEqual(expected, outcome.Error);
            Assert.IsNull(outcome.Result);
        }
    }
}
