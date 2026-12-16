using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave25B608Tests
    {
        // WORKING_VALUE: synthetic profile IDs, deliveries and company names.
        readonly Guid profile = Guid.NewGuid();
        readonly Guid other = Guid.NewGuid();
        readonly Guid first = Guid.NewGuid();
        readonly Guid second = Guid.NewGuid();

        [Test]
        public void RenameAndReloadPreserveBothNames()
        {
            var original = ReceiptCompanyHistory.Empty.Issue(profile, first, "A");
            var renamed = original.Issue(profile, second, "B");
            var entries = renamed.Export(profile);
            var loaded = ReceiptCompanyHistory.Restore(profile, entries);
            Array.Clear(entries, 0, entries.Length);

            Assert.That(original.Find(profile, second), Is.Null);
            Assert.That(renamed.Find(profile, first), Is.EqualTo("A"));
            Assert.That(loaded.DisplayName(profile, first), Is.EqualTo("A"));
            Assert.That(loaded.DisplayName(profile, second), Is.EqualTo("B"));
        }

        [Test]
        public void ProfilesCanShareDeliveryIdsWithoutSharingNames()
        {
            var history = ReceiptCompanyHistory.Empty.Issue(profile, first, "A");
            Assert.That(history.Find(other, first), Is.Null);
            Assert.That(history.Export(other), Is.Empty);
            Assert.Throws<ArgumentException>(() => ReceiptCompanyHistory.Restore(other, history.Export(profile)));

            var both = history.Issue(other, first, "B");
            var loaded = ReceiptCompanyHistory.Restore(profile, both.Export(profile));
            Assert.That(loaded.Find(other, first), Is.Null);
            Assert.That(loaded.Find(profile, first), Is.EqualTo("A"));
            Assert.That(both.Find(other, first), Is.EqualTo("B"));
        }

        [Test]
        public void LegacyReceiptDoesNotBorrowCurrentName()
        {
            var history = ReceiptCompanyHistory.Restore(profile, Array.Empty<ReceiptCompanyHistory.Entry>())
                .Issue(profile, second, "B");
            Assert.That(history.DisplayName(profile, first), Is.EqualTo("brak danych"));
        }

        [Test]
        public void RetryIsIdempotentAndConflictCannotRewriteHistory()
        {
            var history = ReceiptCompanyHistory.Empty.Issue(profile, first, "A");
            Assert.That(history.Issue(profile, first, "A"), Is.SameAs(history));
            Assert.Throws<InvalidOperationException>(() => history.Issue(profile, first, "B"));
            Assert.That(history.Find(profile, first), Is.EqualTo("A"));
        }

        [Test]
        public void RestoreDeduplicatesAndRejectsConflicts()
        {
            var a = new ReceiptCompanyHistory.Entry(profile, first, "A");
            var b = new ReceiptCompanyHistory.Entry(profile, first, "B");
            var loaded = ReceiptCompanyHistory.Restore(profile, new[] { a, a });
            Assert.That(loaded.Export(profile), Has.Length.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() =>
                ReceiptCompanyHistory.Restore(profile, new[] { a, b }));
        }

        [Test]
        public void EmptyKeysAndBlankNamesAreRejected()
        {
            var history = ReceiptCompanyHistory.Empty;
            Assert.Throws<ArgumentException>(() => history.Issue(Guid.Empty, first, "A"));
            Assert.Throws<ArgumentException>(() => history.Issue(profile, Guid.Empty, "A"));
            Assert.Throws<ArgumentException>(() => history.Issue(profile, first, " "));
        }
    }
}
