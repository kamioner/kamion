using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerHandoff;

namespace Game.Tests.EditMode
{
    // All example minutes are WORKING_VALUE.
    public sealed class B8008Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Place Site = new Place("A", 10, 30, 12, 25, 4);

        [Test]
        public void EarlierFinishBeatsShorterTravel()
        {
            var later = new Place("B", 15, 30, 9, 21, 1);
            var result = Choose(Pallets | CargoFit.Feature.LooseBulk, new[] { later, Site }, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual("A", result.Meeting.Value.PlaceId);
            Assert.AreEqual(12L, result.Meeting.Value.From);
            Assert.AreEqual(17L, result.Meeting.Value.To);
        }

        [Test]
        public void ShorterTravelBeatsId()
        {
            var near = new Place("Z", 12, 22, 10, 30, 3);
            Assert.AreEqual("Z", Choose(Pallets, new[] { Site, near }, 5).Meeting.Value.PlaceId);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReordering()
        {
            var places = new[] { new Place("a", 12, 30, 10, 30, 4), Site };
            var first = Choose(Pallets, places, 5).Meeting.Value;
            Assert.AreEqual("A", first.PlaceId);
            Assert.AreEqual(first, Choose(Pallets, places, 5).Meeting.Value);
            Assert.AreEqual(first, Choose(Pallets, new[] { Site, places[0] }, 5).Meeting.Value);
            Assert.AreEqual("a", places[0].Id);
            Assert.AreEqual(Site, places[1]);
        }

        [Test]
        public void TouchingWindowsDoNotFit()
        {
            CheckFailure(Outcome.Infeasible, 1, new Place("P", 0, 10, 10, 20, 0));
        }

        [Test]
        public void ExactFitAcrossMidnight()
        {
            var place = new Place("P", 1438, 1443, 1435, 1448, 0);
            var meeting = Choose(Pallets, new[] { place }, 5).Meeting.Value;
            Assert.AreEqual(1438L, meeting.From);
            Assert.AreEqual(1443L, meeting.To);
        }

        [Test]
        public void LastMinuteDoesNotWrap()
        {
            const long end = long.MaxValue;
            var place = new Place("P", end - 2, end, end - 1, end, 0);
            Assert.AreEqual(end, Choose(Pallets, new[] { place }, 1).Meeting.Value.To);
            CheckFailure(Outcome.Infeasible, 2, place);
        }

        [Test]
        public void EmptyAndShortOffersAreInfeasible()
        {
            CheckFailure(Outcome.Infeasible, 1);
            CheckFailure(Outcome.Infeasible, 14, Site);
        }

        [Test]
        public void InvalidIdOrDuplicateInvalidatesEntireOrder()
        {
            CheckFailure(Outcome.InvalidData, 1, Site, Site);
            foreach (string id in new[] { null, "", " ", " A" })
                CheckFailure(Outcome.InvalidData, 1, Site, new Place(id, 1, 2, 1, 2, 0));
        }

        [Test]
        public void RejectsMalformedWindowsAndTravel()
        {
            CheckFailure(Outcome.InvalidData, 1, new Place("P", -1, 2, 1, 3, 0));
            CheckFailure(Outcome.InvalidData, 1, new Place("P", 2, 2, 1, 3, 0));
            CheckFailure(Outcome.InvalidData, 1, new Place("P", 1, 2, 3, 2, 0));
            CheckFailure(Outcome.InvalidData, 1, new Place("P", 1, 2, -1, 3, 0));
            CheckFailure(Outcome.InvalidData, 1, new Place("P", 1, 2, 1, 3, -1));
        }

        [Test]
        public void RejectsMissingListAndNonPositiveService()
        {
            CheckFailure(Outcome.InvalidData, 1, null);
            CheckFailure(Outcome.InvalidData, 0, Site);
            CheckFailure(Outcome.InvalidData, -1, Site);
        }

        [Test]
        public void UnknownCargoStopsBeforeValidation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8 | Pallets, CargoFit.Verdict.Unknown);
        }

        [Test]
        public void IncompatibleCargoStopsBeforeValidation()
        {
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckBlocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Choose(declared, null, 0);
            Assert.AreEqual(expected, result.Cargo);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Meeting);
        }

        private static void CheckFailure(Outcome expected, long minutes, params Place[] places)
        {
            var result = Choose(Pallets, places, minutes);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Meeting);
        }
    }
}
