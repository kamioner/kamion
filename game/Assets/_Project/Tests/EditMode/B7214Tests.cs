using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsCores;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic quantities and rates in grosze.
    public sealed class B7214Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Entry Issue(string id, long units, long rate) =>
            new Entry(id, "B", "H", Kind.Issue, units, rate);

        private static Entry Return(string id, long units) =>
            new Entry(id, "B", "H", Kind.Accepted, units);

        private static void Check(long refund, long excess, params Entry[] history)
        {
            var result = Settle(Pallets | CargoFit.Feature.Refrigeration, history);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(refund, result.Result.Value.RefundGrosze);
            Assert.AreEqual(excess, result.Result.Value.UncoveredUnits);
        }

        [Test]
        public void PartialReturnsSpanRatesInEventOrder()
        {
            var history = new[] { Issue("z", 3, 125), Issue("a", 2, 200),
                Return("r1", 1), Return("r2", 3) };
            var original = (Entry[])history.Clone();
            Check(575, 0, history);
            Check(575, 0, history);
            CollectionAssert.AreEqual(original, history);
        }

        [Test]
        public void RejectionDoesNotConsumeOrCountAsExcess()
        {
            Check(250, 1, Issue("i", 2, 125), new Entry("x", "B", "H", Kind.Rejected, 5),
                Return("r", 3));
        }

        [Test]
        public void OnlyPaidMatchingIssuesAreEligible()
        {
            Check(90, 2, Issue("i", 4, 0), new Entry("I", "b", "H", Kind.Issue, 3, 5),
                new Entry("j", "B", "h", Kind.Issue, 4, 7), Issue("k", 1, 90), Return("r", 3));
        }

        [Test]
        public void FutureIssuesCannotCoverEarlierReturns()
        {
            Check(100, 2, Return("r", 2), Issue("i", 3, 100), Return("s", 1));
        }

        [Test]
        public void EmptyAndMaximumValues()
        {
            Check(0, 0);
            Check(long.MaxValue, long.MaxValue, Return("x", long.MaxValue),
                Issue("i", long.MaxValue, 1), Return("r", long.MaxValue));
        }

        [Test]
        public void CargoGatePrecedesHistoryValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Settle(declared, null);
                Assert.AreEqual(declared == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Status);
                Assert.IsFalse(result.Result.HasValue);
            }
        }

        [Test]
        public void InvalidIdentifiersAndDuplicates()
        {
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null));
            foreach (var invalid in new[] { Issue(" ", 1, 1), new Entry("r", null, "H", Kind.Accepted, 1),
                new Entry("x", "B", "", Kind.Rejected, 1), Return("i", 1) })
                Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { Issue("i", 1, 1), invalid }));
        }

        [Test]
        public void InvalidRangesAndKinds()
        {
            foreach (var invalid in new[] { Issue("i", 0, 1), Issue("i", 1, -1), Return("r", -1),
                new Entry("x", "B", "H", Kind.Rejected, 1, 1), new Entry("y", "B", "H", (Kind)99, 1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { invalid }));
        }

        [Test]
        public void OverflowInProductOrTotals()
        {
            Assert.Throws<OverflowException>(() => Settle(Pallets,
                new[] { Issue("i", 2, long.MaxValue), Return("r", 2) }));
            Assert.Throws<OverflowException>(() => Settle(Pallets,
                new[] { Issue("i", 1, long.MaxValue), Issue("j", 1, 1), Return("r", 2) }));
            Assert.Throws<OverflowException>(() => Settle(Pallets,
                new[] { Return("r", long.MaxValue), Return("s", 1) }));
        }
    }
}
