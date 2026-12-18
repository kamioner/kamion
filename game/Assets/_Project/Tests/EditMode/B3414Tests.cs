using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GritReceiptMatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trip IDs, weights and tolerances.
    public class B3414Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly Ticket[] Empty = Array.Empty<Ticket>();

        [Test]
        public void MatchesByIdAndIncludesBothToleranceBoundariesInCleanResult()
        {
            var issued = new[] { new Ticket("Z", 50), new Ticket("A", 20), new Ticket("B", 30) };
            var confirmed = new[] { new Ticket("B", 28), new Ticket("Z", 50), new Ticket("A", 22) };
            var result = Match(Bulk | CargoFit.Feature.Pallets, issued, confirmed, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(0, result.Issues.Count);
            Assert.AreEqual("Z", issued[0].TripId);
            Assert.AreEqual("B", confirmed[0].TripId);
        }

        [Test]
        public void OppositeDifferencesDoNotCancel()
        {
            var issues = Match(Bulk, new[] { new Ticket("b", 20), new Ticket("Z", 10) },
                new[] { new Ticket("Z", 13), new Ticket("b", 17) }, 2).Issues;
            Assert.AreEqual(2, issues.Count);
            Assert.AreEqual("Z", issues[0].TripId);
            Assert.AreEqual(Reason.OutsideTolerance, issues[0].Reason);
            Assert.AreEqual(3L, issues[0].DifferenceKg);
            Assert.AreEqual("b", issues[1].TripId);
            Assert.AreEqual(-3L, issues[1].DifferenceKg);
        }

        [Test]
        public void MissingTicketsAreDistinctFromZeroWeight()
        {
            var issues = Match(Bulk, new[] { new Ticket("a", 0) },
                new[] { new Ticket("A", 0) }, long.MaxValue).Issues;
            Assert.AreEqual(2, issues.Count);
            Assert.AreEqual("A", issues[0].TripId);
            Assert.AreEqual(Reason.MissingIssue, issues[0].Reason);
            Assert.IsNull(issues[0].DifferenceKg);
            Assert.AreEqual("a", issues[1].TripId);
            Assert.AreEqual(Reason.MissingConfirmation, issues[1].Reason);
            Assert.IsNull(issues[1].DifferenceKg);
        }

        [Test]
        public void FullRangeDifferencesAreExact()
        {
            var issues = Match(Bulk, new[] { new Ticket("A", 0), new Ticket("B", long.MaxValue) },
                new[] { new Ticket("B", 0), new Ticket("A", long.MaxValue) }, 0).Issues;
            Assert.AreEqual(long.MaxValue, issues[0].DifferenceKg);
            Assert.AreEqual(-long.MaxValue, issues[1].DifferenceKg);
        }

        [Test]
        public void DuplicateOnEitherSideInvalidatesReport()
        {
            var duplicates = new[] { new Ticket("A", 1), new Ticket("A", 2) };
            Assert.Throws<ArgumentException>(() => Match(Bulk, duplicates, Empty, 0));
            Assert.Throws<ArgumentException>(() => Match(Bulk, Empty, duplicates, 0));
        }

        [Test]
        public void InvalidInputIsNotACleanReport()
        {
            Assert.Throws<ArgumentNullException>(() => Match(Bulk, null, Empty, 0));
            Assert.Throws<ArgumentNullException>(() => Match(Bulk, Empty, null, 0));
            Assert.Throws<ArgumentException>(() => Match(Bulk, new[] { default(Ticket) }, Empty, 0));
            Assert.Throws<ArgumentException>(() => Match(Bulk, Empty, new[] { new Ticket(" ", 0) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Bulk, Empty, Empty, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Bulk, new[] { new Ticket("A", -1) }, Empty, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Bulk, Empty, new[] { new Ticket("A", long.MinValue) }, 0));
        }

        [Test]
        public void UnknownSkipsInputProcessing()
        {
            var result = Match(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.AreEqual(0, result.Issues.Count);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Match((CargoFit.Feature)8, Empty, Empty, 0).Status);
        }

        [Test]
        public void IncompatibleSkipsInputProcessing()
        {
            var result = Match(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.AreEqual(0, result.Issues.Count);
        }
    }
}
