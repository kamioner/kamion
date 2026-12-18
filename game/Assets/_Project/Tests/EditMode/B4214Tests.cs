using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ApiaryDeposit;

namespace Game.Tests
{
    // B-4214. Example amounts and simulation minutes are WORKING_VALUE.
    public sealed class B4214Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesIssueRatesAndOrdersApiariesOrdinally()
        {
            var issues = new[]
            {
                new Issue("a", "a", 0, 800), new Issue("A", "Z", 5, 120),
                new Issue("B", "Z", 5, 350), new Issue("C", "Z", 5, 200)
            };
            var returns = new[] { new Return("C", 9), new Return("A", 5), new Return("a", 1) };
            var result = Settle(Pallets | CargoFit.Feature.Refrigeration, issues, returns);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.AreEqual(2, result.Balances.Count);
            Assert.AreEqual("Z", result.Balances[0].ApiaryId);
            Assert.AreEqual(320L, result.Balances[0].ReleasedGrosz);
            Assert.AreEqual(350L, result.Balances[0].RemainingGrosz);
            Assert.AreEqual("a", result.Balances[1].ApiaryId);
            Assert.AreEqual(800L, result.Balances[1].ReleasedGrosz);
            Assert.AreEqual(0L, result.Balances[1].RemainingGrosz);
            Assert.AreEqual("a", issues[0].DrumId);
            Assert.AreEqual("C", returns[0].DrumId);
        }

        [TestCase("X", 6)]
        [TestCase("A", 4)]
        public void UnmatchedReturnLeavesDepositOpen(string drum, int minute)
        {
            var result = Settle(Pallets, new[] { new Issue("A", "P", 5, 120) },
                new[] { new Return(drum, minute) });
            Assert.AreEqual(Outcome.NoMatch, result.Status);
            Assert.AreEqual(0L, result.Balances[0].ReleasedGrosz);
            Assert.AreEqual(120L, result.Balances[0].RemainingGrosz);
        }

        [Test]
        public void OnlyOneEligibleReturnReleasesMoney()
        {
            var result = Settle(Pallets, new[] { new Issue("A", "P", 5, 120) },
                new[] { new Return("A", 4), new Return("A", 8), new Return("A", 8), new Return("A", 6) });
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.AreEqual(120L, result.Balances[0].ReleasedGrosz);
            Assert.AreEqual(0L, result.Balances[0].RemainingGrosz);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var result = Settle(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.AreEqual(0, result.Balances.Count);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            var result = Settle(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.AreEqual(0, result.Balances.Count);
        }

        [TestCase(" ", "P", 0, 1)]
        [TestCase("A", "", 0, 1)]
        [TestCase("A", "P", -1, 1)]
        [TestCase("A", "P", 0, -1)]
        public void InvalidIssue(string drum, string apiary, int minute, int rate)
        {
            var result = Settle(Pallets, new[] { new Issue(drum, apiary, minute, rate) }, new Return[0]);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
        }

        [Test]
        public void DuplicateDefinitionEvenAcrossApiariesIsInvalid()
        {
            var issues = new[] { new Issue("A", "P", 0, 1), new Issue("A", "Q", 1, 2) };
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, issues, new Return[0]).Status);
        }

        [TestCase(null, 0)]
        [TestCase("A", -1)]
        public void InvalidReturnDiscardsPartialResults(string drum, int minute)
        {
            var result = Settle(Pallets, new[] { new Issue("A", "P", 0, 1) },
                new[] { new Return("A", 0), new Return(drum, minute) });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Balances.Count);
        }

        [Test]
        public void LimitsApplyPerApiary()
        {
            var max = new Issue("A", "P", 0, long.MaxValue);
            var valid = Settle(Pallets, new[] { max, new Issue("B", "Q", 0, 1) }, new Return[0]);
            Assert.AreEqual(long.MaxValue, valid.Balances[0].RemainingGrosz);
            var overflow = Settle(Pallets, new[] { max, new Issue("B", "P", 0, 1) }, new Return[0]);
            Assert.AreEqual(Outcome.InvalidData, overflow.Status);
            Assert.AreEqual(0, overflow.Balances.Count);
        }

        [Test]
        public void MissingListsDifferFromEmptyLists()
        {
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, null, new Return[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, new Issue[0], null).Status);
            Assert.AreEqual(Outcome.NoMatch, Settle(Pallets, new Issue[0], new Return[0]).Status);
        }
    }
}
