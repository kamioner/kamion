using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1001Tests
    {
        // WORKING_VALUE: synthetic company and offer IDs.
        const string K = "Knyszyn", B = "Białystok";

        [Test]
        public void UnlockAndWithdrawalCountOnceForSelectedDirection()
        {
            var before = new BackhaulIndex(new[]
            {
                ("A", K, B, true), ("X", K, B, true), ("C", K, B, true),
                ("X", K, B, true), ("N", K, B, false), ("R", B, K, true)
            });
            var after = new BackhaulIndex(new[]
            {
                ("N", K, B, true), ("C", K, B, true), ("X", K, B, false),
                ("N", K, B, true), ("A", K, B, true), ("R", B, K, true)
            });

            var changes = after.ChangesSince(before, K, B);
            Assert.That(changes.Added, Is.EqualTo(new[] { "N" }));
            Assert.That(changes.Withdrawn, Is.EqualTo(new[] { "X" }));
            var reverse = after.ChangesSince(before, B, K);
            Assert.That(reverse.Added, Is.Empty);
            Assert.That(reverse.Withdrawn, Is.Empty);
            Assert.That(after.Find(K, B), Is.EqualTo(new[] { "N", "C", "N", "A" }));
        }

        [Test]
        public void EachSideKeepsFirstOccurrenceOrder()
        {
            var before = Route("z", "a", "z", "M");
            var changes = Route("y", "M", "b", "y").ChangesSince(before, K, B);
            Assert.That(changes.Added, Is.EqualTo(new[] { "y", "b" }));
            Assert.That(changes.Withdrawn, Is.EqualTo(new[] { "z", "a" }));
        }

        [Test]
        public void ReorderingAloneChangesNothing()
        {
            var changes = Route("C", "A").ChangesSince(Route("A", "C"), K, B);
            Assert.That(changes.Added, Is.Empty);
            Assert.That(changes.Withdrawn, Is.Empty);
        }

        static BackhaulIndex Route(params string[] ids) =>
            new BackhaulIndex(System.Array.ConvertAll(ids, id => (id, K, B, true)));
    }
}
