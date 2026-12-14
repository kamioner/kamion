using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public class S24CashReconciliationTests
    {
        // WORKING_VALUE: all times, event IDs and PLN amounts are synthetic.
        static readonly TimeSpan Midnight = TimeSpan.FromDays(2);
        static readonly CashEvent Expense = new CashEvent(
            Guid.Parse("00000000-0000-0000-0000-000000000001"), Midnight - TimeSpan.FromTicks(1), -20.01m);
        static readonly CashEvent Correction = new CashEvent(
            Guid.Parse("00000000-0000-0000-0000-000000000002"), Midnight, 3.02m);

        [Test]
        public void RemovingMidnightCorrectionLeavesOnlySecondDayShortOfEvents()
        {
            var closes = new[] { 79.99m, 83.01m };
            var journal = new[] { Correction, Expense };
            var full = CashReconciliation.Audit(1, 100m, closes, journal);
            var missing = CashReconciliation.Audit(1, 100m, closes, new[] { Expense });

            CollectionAssert.AreEqual(new[] { Expense.Id }, full[0].EventIds);
            CollectionAssert.AreEqual(new[] { Correction.Id }, full[1].EventIds);
            Assert.AreEqual(100m, full[0].OpeningPln);
            Assert.AreEqual(79.99m, full[0].ExpectedClosingPln);
            Assert.AreEqual(79.99m, full[1].OpeningPln);
            Assert.AreEqual(83.01m, full[1].ExpectedClosingPln);
            Assert.AreEqual(0m, full[0].DifferencePln);
            Assert.AreEqual(0m, full[1].DifferencePln);
            Assert.AreEqual(0m, missing[0].DifferencePln);
            Assert.AreEqual(2, missing[1].SimulationDay);
            Assert.AreEqual(79.99m, missing[1].ExpectedClosingPln);
            Assert.AreEqual(83.01m, missing[1].ObservedClosingPln);
            Assert.AreEqual(3.02m, missing[1].DifferencePln);
            Assert.IsEmpty(missing[1].DuplicateIds);
            CollectionAssert.AreEqual(new[] { Correction, Expense }, journal);
            CollectionAssert.AreEqual(new[] { 79.99m, 83.01m }, closes);
            TestContext.WriteLine($"WORKING_VALUE PLN {Expense.Id} {Expense.SimulationTime:c} {Expense.SignedPln}, " +
                $"{Correction.Id} {Correction.SimulationTime:c} +{Correction.SignedPln}");
            foreach (var report in new[] { full, missing })
                foreach (var day in report)
                    TestContext.WriteLine($"{(report == full ? "full" : "missing")} day={day.SimulationDay} " +
                        $"opening={day.OpeningPln} expected={day.ExpectedClosingPln} " +
                        $"observed={day.ObservedClosingPln} difference={day.DifferencePln}");
        }

        [Test]
        public void ReplayedExpenseAcrossMidnightIsReportedSeparately()
        {
            var replay = new CashEvent(Expense.Id, Midnight, Expense.SignedPln);
            var days = CashReconciliation.Audit(1, 100m, new[] { 79.99m, 83.01m },
                new[] { replay, Expense, Correction });
            Assert.IsEmpty(days[0].DuplicateIds);
            CollectionAssert.AreEqual(new[] { Expense.Id }, days[1].DuplicateIds);
            CollectionAssert.AreEqual(new[] { Correction.Id }, days[1].EventIds);
            Assert.AreEqual(0m, days[1].DifferencePln);
            TestContext.WriteLine($"WORKING_VALUE day=2 duplicate={days[1].DuplicateIds[0]} difference={days[1].DifferencePln}");
        }

        [Test]
        public void MissingExpenseDoesNotCarryIntoNextDay()
        {
            var days = CashReconciliation.Audit(1, 100m, new[] { 79.99m, 83.01m }, new[] { Correction });
            Assert.AreEqual(-20.01m, days[0].DifferencePln);
            Assert.AreEqual(0m, days[1].DifferencePln);
        }

        [Test]
        public void NextMidnightRequiresAnotherClosingReading()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CashReconciliation.Audit(1, 100m, new[] { 79.99m }, new[] { Correction }));
        }
    }
}
