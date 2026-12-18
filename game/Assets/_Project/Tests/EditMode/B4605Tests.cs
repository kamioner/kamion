using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.WindowRackDeck;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loads and limits.
    public class B4605Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesQueueAndUsesBothLimits()
        {
            var racks = new[] { new Rack("Z", 4, 4), new Rack("A", 6, 5),
                new Rack("a", 9, 2), new Rack("B", 2, 1), new Rack("C", 1, 8) };
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, racks, 10, 10, 1);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(3, result.Trips.Count);
            CheckTrip(result.Trips[0], "Z", "A", 2, 10, 10);
            CheckTrip(result.Trips[1], "a", "a", 1, 9, 2);
            CheckTrip(result.Trips[2], "B", "C", 2, 3, 10);
            Assert.AreEqual("Z", racks[0].Id);
            Assert.AreEqual("A", racks[1].Id);
        }

        static void CheckTrip(Trip trip, string first, string last, int count, long mass, long length)
        {
            Assert.AreEqual(first, trip.FirstId);
            Assert.AreEqual(last, trip.LastId);
            Assert.AreEqual(count, trip.Count);
            Assert.AreEqual(mass, trip.UsedG);
            Assert.AreEqual(length, trip.UsedMm);
            Assert.AreEqual(10L, trip.LimitG);
            Assert.AreEqual(10L, trip.LimitMm);
        }

        [Test]
        public void GapOnlyBetweenRacks()
        {
            var pair = new[] { new Rack("X", 1, 5), new Rack("Y", 1, 5) };
            Assert.AreEqual(1, Plan(Pallets, pair, 10, 10, 0).Trips.Count);
            var split = Plan(Pallets, pair, 10, 10, 1);
            Assert.AreEqual(2, split.Trips.Count);
            CheckTrip(split.Trips[0], "X", "X", 1, 1, 5);
            CheckTrip(split.Trips[1], "Y", "Y", 1, 1, 5);
        }

        [Test]
        public void ClearancePrecedesValidation()
        {
            CheckDenied(null, CargoFit.Verdict.Unknown);
            CheckDenied((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckDenied(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckDenied(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        static void CheckDenied(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Plan(declared, null, 0, 0, -1);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.NoClearance, result.Status);
            Assert.AreEqual(0, result.Trips.Count);
        }

        [Test]
        public void OversizeCancelsAllTrips()
        {
            foreach (var bad in new[] { new Rack("Z", 11, 1), new Rack("Z", 1, 11) })
            {
                var result = Plan(Pallets, new[] { new Rack("A", 10, 10), bad }, 10, 10, 0);
                Assert.AreEqual(Outcome.Oversized, result.Status);
                Assert.AreEqual("Z", result.BlockingId);
                Assert.AreEqual(0, result.Trips.Count);
            }
        }

        [Test]
        public void RejectsMalformedDataEvenAfterOversize()
        {
            var one = new[] { new Rack("A", 1, 1) };
            Invalid(null);
            Invalid(one, 0, 1, 0);
            Invalid(one, 1, -1, 0);
            Invalid(one, 1, 1, -1);
            Invalid(new[] { new Rack("A", 2, 1), one[0] });
            foreach (var id in new[] { null, "", " " })
                Invalid(new[] { new Rack(id, 1, 1) });
            Invalid(new[] { new Rack("B", 0, 1) });
            Invalid(new[] { new Rack("B", 1, -1) });
        }

        static void Invalid(Rack[] racks, long mass = 1, long length = 1, long gap = 0)
        {
            var result = Plan(Pallets, racks, mass, length, gap);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Trips.Count);
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(Pallets, new Rack[0], 1, 1, 0);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(0, result.Trips.Count);
        }

        [Test]
        public void LargeValuesSplitWithoutWrapping()
        {
            const long max = long.MaxValue;
            var last = new Rack("B", 1, 1);
            foreach (var first in new[] { new Rack("A", max, 1), new Rack("A", 1, max) })
                Assert.AreEqual(2, Plan(Pallets, new[] { first, last }, max, max, 0).Trips.Count);
            var pair = new[] { new Rack("A", 1, 1), last };
            Assert.AreEqual(2, Plan(Pallets, pair, max, max, max).Trips.Count);
            Assert.AreEqual(max, Plan(Pallets, pair, max, max, max - 2).Trips[0].UsedMm);
        }
    }
}
