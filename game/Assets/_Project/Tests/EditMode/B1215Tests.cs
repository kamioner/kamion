using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Status = Game.Gameplay.ReturnChoiceFallback.Status;

namespace Game.Tests.EditMode
{
    public sealed class B1215Tests
    {
        // WORKING_VALUE: synthetic IDs.
        static DepartureOffers Snapshot(string from, string to, params string[] ids) =>
            new DepartureOffers(new BackhaulIndex(ids.Select(id => (id, from, to, true))), from, to);

        [TestCase("X", "Y", "A,B", "C,B,A", Status.Suggested, "B")]
        [TestCase("Y", "X", "A,B", "C,B,A", Status.DifferentPair, null)]
        [TestCase("X", "Y", "D", "C,B,A", Status.NoMatch, null)]
        [TestCase("X", "Y", "D,A", "D,a,A", Status.Suggested, "A")]
        [TestCase("X", "Y", "A,B,C", "", Status.NoMatch, null)]
        [TestCase("X", "Y", "A,B,C", "C,C,A", Status.Suggested, "C")]
        public void SuggestsOnlySavedAndAvailableIdsInPlayerOrder(string from, string to,
            string available, string order, Status expected, string expectedId)
        {
            var saved = Snapshot("X", "Y", "A", "B", "C");
            var current = Snapshot(from, to, available.Split(','));
            var preferences = order.Length == 0 ? System.Array.Empty<string>() : order.Split(',');

            var result = ReturnChoiceFallback.Suggest(saved, current, preferences);

            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.OfferId, Is.EqualTo(expectedId));
            Assert.That(current.OfferIds, Is.EqualTo(available.Split(',')));
        }
    }
}
