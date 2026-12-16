using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1101Tests
    {
        // WORKING_VALUE: synthetic offer and company IDs.
        static DepartureOffers Snapshot(string ids, string delivery = "R", string home = "H") =>
            new DepartureOffers(new BackhaulIndex(ids.Select(id => (id.ToString(), delivery, home, true))),
                delivery, home);

        [TestCase("ABC", "CDA", "AC")]
        [TestCase("AAaBCB", "CCAA", "AC")]
        [TestCase("ABC", "D", "")]
        [TestCase("", "A", "")]
        [TestCase("A", "", "")]
        public void KeepsFirstOccurrenceInDepartureOrder(string first, string second, string expected)
        {
            var before = Snapshot(first);
            var current = Snapshot(second);
            Assert.That(DepartureRetention.TryFind(before, current, out var ids), Is.True);
            Assert.That(ids, Is.EqualTo(expected.Select(id => id.ToString()).ToArray()));
            Assert.That(string.Concat(before.OfferIds), Is.EqualTo(first));
            Assert.That(string.Concat(current.OfferIds), Is.EqualTo(second));
        }

        [TestCase("H", "R")]
        [TestCase("R", "X")]
        [TestCase("X", "H")]
        public void RejectsChangedPairEvenWithMatchingIds(string delivery, string home)
        {
            Assert.That(DepartureRetention.TryFind(Snapshot("ABC"), Snapshot("CDA", delivery, home),
                out var ids), Is.False);
            Assert.That(ids, Is.Empty);
        }
    }
}
