using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic PLN amounts and tick offsets from midnight.
    public class B1005Tests
    {
        [TestCase(-2, -1, 10, 1, 1)]
        [TestCase(-1, 0, 10, 1, 2)]
        [TestCase(0, -1, 10, 2, 1)]
        [TestCase(0, 0, 11, 2, 2)]
        public void DayChangeFollowsJournalOrder(int start, int end, int amount, int originalDay, int variantDay)
        {
            var id = Guid.NewGuid();
            var midnight = TimeSpan.FromDays(2);
            var conflicts = ReceiptConflict.Find(new[]
            {
                new CashEvent(id, midnight + TimeSpan.FromTicks(start), 10m),
                new CashEvent(id, midnight + TimeSpan.FromTicks(end), amount)
            });

            Assert.That(conflicts.Count, Is.EqualTo(1));
            var conflict = conflicts[0];
            Assert.That(conflict.OriginalDayIndex, Is.EqualTo(originalDay));
            Assert.That(conflict.VariantDayIndex, Is.EqualTo(variantDay));
            Assert.That(conflict.DayChanged, Is.EqualTo(originalDay != variantDay));
            Assert.That(conflict.TimeChanged, Is.EqualTo(start != end));
            Assert.That(conflict.AmountChanged, Is.EqualTo(amount != 10));
        }

        [Test]
        public void ExactCopyAtMidnightIsIgnored()
        {
            var receipt = new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(2), 10m);
            Assert.That(ReceiptConflict.Find(new[] { receipt, receipt }), Is.Empty);
        }
    }
}
