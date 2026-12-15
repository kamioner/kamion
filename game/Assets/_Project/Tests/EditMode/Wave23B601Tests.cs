using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation days, receipts and PLN balances.
    public class Wave23B601Tests
    {
        [TestCase(1)]
        [TestCase(-1)]
        public void OppositeDifferencesKeepFirstAlarm(int sign)
        {
            decimal delta = sign * 0.01m;
            var audit = CashReconciliation.Audit(5, 100m,
                new[] { 100m, 100m + delta, 100m }, Array.Empty<CashEvent>());

            Assert.That(audit[2].DifferencePln, Is.EqualTo(-delta));
            var first = FirstBalanceMismatch.Find(audit);
            Assert.That(first, Is.SameAs(audit[1]));
            Assert.That(first.DifferencePln, Is.EqualTo(delta));
        }

        [Test]
        public void MidnightIncludesNewReceiptAndReportsPriorDayDuplicate()
        {
            var prior = Guid.NewGuid();
            var current = Guid.NewGuid();
            var midnight = TimeSpan.FromDays(8);
            var audit = CashReconciliation.Audit(7, 100m, new[] { 120m, 114m }, new[]
            {
                new CashEvent(prior, midnight, 20m),
                new CashEvent(current, midnight, -5m),
                new CashEvent(prior, midnight - TimeSpan.FromTicks(1), 20m)
            });

            var first = FirstBalanceMismatch.Find(audit);
            Assert.That(first.SimulationDay, Is.EqualTo(8));
            Assert.That(first.OpeningPln, Is.EqualTo(120m));
            Assert.That(first.EventIds, Is.EqualTo(new[] { current }));
            Assert.That(first.DuplicateIds, Is.EqualTo(new[] { prior }));
            Assert.That(first.ExpectedClosingPln, Is.EqualTo(115m));
            Assert.That(first.ObservedClosingPln, Is.EqualTo(114m));
            Assert.That(first.DifferencePln, Is.EqualTo(-1m));
        }

        [Test]
        public void EmptyHistoryHasNoAlarm()
        {
            var audit = CashReconciliation.Audit(0, 0m, Array.Empty<decimal>(), Array.Empty<CashEvent>());
            Assert.That(FirstBalanceMismatch.Find(audit), Is.Null);
        }

        [Test]
        public void BalancedDaysWithDuplicateHaveNoAlarm()
        {
            var id = Guid.NewGuid();
            var audit = CashReconciliation.Audit(0, 10m, new[] { 12m, 12m }, new[]
            {
                new CashEvent(id, TimeSpan.Zero, 2m),
                new CashEvent(id, TimeSpan.FromDays(1), 2m)
            });
            Assert.That(FirstBalanceMismatch.Find(audit), Is.Null);
        }
    }
}
