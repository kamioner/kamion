using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic journal amounts and simulation times.
    public class Wave23B604Tests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void ThirdOccurrenceAfterCopyRetainsBothVersions(bool changeTime)
        {
            var first = new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(1), 10m);
            var third = new CashEvent(first.Id, changeTime ? TimeSpan.Zero : first.SimulationTime,
                changeTime ? first.SignedPln : -10m);
            var journal = new[] { first, first, third };
            var snapshot = (CashEvent[])journal.Clone();

            var conflicts = ReceiptConflict.Find(journal);

            CollectionAssert.AreEqual(snapshot, journal);
            Assert.AreEqual(1, conflicts.Count);
            var conflict = conflicts[0];
            Assert.AreEqual(0, conflict.OriginalIndex);
            Assert.AreEqual(first, conflict.Original);
            Assert.AreEqual(2, conflict.VariantIndex);
            Assert.AreEqual(third, conflict.Variant);
            Assert.AreEqual(changeTime, conflict.TimeChanged);
            Assert.AreEqual(!changeTime, conflict.AmountChanged);
        }

        [Test]
        public void CopiesAndSeparateJournalsAreIndependent()
        {
            var a = new CashEvent(Guid.NewGuid(), TimeSpan.Zero, 10m);
            var b = new CashEvent(a.Id, TimeSpan.Zero, 20m);
            Assert.IsEmpty(ReceiptConflict.Find(new[] { a, a, a }));
            Assert.IsEmpty(ReceiptConflict.Find(new[] { b }));
        }

        [Test]
        public void EachNewVersionUsesFirstIndexEvenWithInterleavedIds()
        {
            var other = new CashEvent(Guid.NewGuid(), TimeSpan.Zero, 1m);
            var a = new CashEvent(Guid.NewGuid(), TimeSpan.Zero, 10m);
            var b = new CashEvent(a.Id, TimeSpan.FromTicks(1), 10m);
            var c = new CashEvent(a.Id, TimeSpan.FromTicks(2), 20m);
            var journal = new[] { other, a, b, other, c, b, a };
            var conflicts = ReceiptConflict.Find(journal);
            Assert.AreEqual(2, conflicts.Count);
            Assert.AreEqual(2, conflicts[0].VariantIndex);
            Assert.AreEqual(1, conflicts[1].OriginalIndex);
            Assert.AreEqual(4, conflicts[1].VariantIndex);
            Assert.IsTrue(conflicts[1].AmountChanged && conflicts[1].TimeChanged);
            journal[1] = other;
            Assert.AreEqual(a, conflicts[1].Original);
        }
    }
}
