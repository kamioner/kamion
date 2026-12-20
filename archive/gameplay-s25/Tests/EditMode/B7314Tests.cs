using System;
using Game.Gameplay;
using NUnit.Framework;
using D = Game.Gameplay.BalloonMeetDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: stand IDs and deposits in grosze.
    public class B7314Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, bool)[] NoReturns = Array.Empty<(string, bool)>();

        [Test]
        public void MixedReturnsBalanceAndPreserveEventOrder()
        {
            var deposits = new[] { ("a", 101L), ("A", 202L), ("B", 303L), ("Z", 404L) };
            var events = new[] { ("Z", true), ("B", false) };
            var first = D.Settle(Pallets | CargoFit.Feature.LooseBulk, deposits, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            var report = first.Result;
            Assert.AreEqual(1010L, report.CollectedGr);
            Assert.AreEqual(303L, report.ReleasedGr);
            Assert.AreEqual(404L, report.AwaitingAssessmentGr);
            Assert.AreEqual(303L, report.OpenGr);
            Assert.AreEqual(report.CollectedGr, report.OpenGr + report.ReleasedGr + report.AwaitingAssessmentGr);
            CollectionAssert.AreEqual(new[]
            {
                ("Z", 404L, D.State.AwaitingAssessment), ("B", 303L, D.State.Released),
                ("A", 202L, D.State.Open), ("a", 101L, D.State.Open)
            }, report.Rows);
            CollectionAssert.AreEqual(report.Rows, D.Settle(Pallets, deposits, events).Result.Rows);
            CollectionAssert.AreEqual(new[] { ("a", 101L), ("A", 202L), ("B", 303L), ("Z", 404L) }, deposits);
            CollectionAssert.AreEqual(new[] { ("Z", true), ("B", false) }, events);
        }

        [Test]
        public void EmptyLedgerBalances()
        {
            var report = D.Settle(Pallets, Array.Empty<(string, long)>(), NoReturns).Result;
            Assert.IsEmpty(report.Rows);
            Assert.AreEqual(0L, report.CollectedGr);
        }

        [Test]
        public void MaximumCanRemainOpenOrBeReleased()
        {
            var deposits = new[] { ("S", long.MaxValue) };
            Assert.AreEqual(long.MaxValue, D.Settle(Pallets, deposits, NoReturns).Result.OpenGr);
            var report = D.Settle(Pallets, deposits, new[] { ("S", false) }).Result;
            Assert.AreEqual(long.MaxValue, report.ReleasedGr);
            Assert.AreEqual(0L, report.OpenGr);
        }

        [Test]
        public void OverflowIsRejectedEvenWhenSplitBetweenStates()
        {
            Assert.Throws<OverflowException>(() => D.Settle(Pallets,
                new[] { ("S", long.MaxValue), ("T", 1L) }, new[] { ("S", true) }));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void BlockedBeforeReadingLedger(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var outcome = D.Settle(declared, null, null);
            Assert.AreEqual(expected, outcome.Status);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void MissingCollectionsAndDuplicateDefinitionsAreInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => D.Settle(Pallets, null, NoReturns));
            Assert.Throws<ArgumentNullException>(() => D.Settle(Pallets, new[] { ("S", 1L) }, null));
            Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { ("S", 1L), ("S", 2L) }, NoReturns));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void MissingIdOnEitherSideIsInvalid(string id)
        {
            Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { (id, 1L) }, NoReturns));
            Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { ("S", 1L) }, new[] { (id, true) }));
        }

        [TestCase(0L)]
        [TestCase(-1L)]
        public void DepositMustBePositive(long amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => D.Settle(Pallets, new[] { ("S", amount) }, NoReturns));
        }

        [Test]
        public void ForeignIdIsInvalidEvenIfOnlyCaseDiffers()
        {
            Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { ("S", 1L) }, new[] { ("s", false) }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StandCanOnlyBeReturnedOnce(bool damaged)
        {
            Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { ("S", 1L) },
                new[] { ("S", damaged), ("S", !damaged) }));
        }
    }
}
