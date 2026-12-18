using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FoldCrateLocker;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs, slot counts and simulation minutes.
    public class B6308Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Event Add(string id, long minute, int slots = 1) =>
            new Event(id, minute, Kind.Deposit, slots);

        private static Event Take(string id, long minute) => new Event(id, minute, Kind.Pickup);

        private static void Check(int capacity, Event[] events, Outcome expected, int occupied = 0,
            string failedId = null, long? minute = null)
        {
            var result = Evaluate(Pallets, capacity, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            var operation = result.Operation.Value;
            Assert.AreEqual(expected, operation.Status);
            Assert.AreEqual(occupied, operation.OccupiedSlots);
            Assert.AreEqual(failedId, operation.FailedEvent?.BundleId);
            Assert.AreEqual(minute, operation.FailedEvent?.Minute);
        }

        [Test]
        public void LastSlotReleasedAtDelivery()
        {
            Check(1, new[] { Add("A", 5), Take("Z", 5), Add("Z", 0) }, Outcome.Completed, 1);
        }

        [Test]
        public void ReleasesEntireBundleOnly()
        {
            Check(5, new[] { Add("A", 0, 3), Add("B", 1, 2), Take("A", 2) }, Outcome.Completed, 2);
            Check(1, new Event[0], Outcome.Completed);
        }

        [Test]
        public void FirstOverflowIsAtomicAndOrdinal()
        {
            Check(3, new[] { Take("X", 9), Add("a", 3, 2), Add("Z", 3, 2) },
                Outcome.NoSpace, 2, "a", 3);
        }

        [Test]
        public void MissingPickupPrecedesDeposits()
        {
            Check(1, new[] { Add("A", 2), Take("B", 2), Take("A", 2) },
                Outcome.MissingBundle, 0, "A", 2);
        }

        [Test]
        public void CannotCollectTwice()
        {
            Check(2, new[] { Add("A", 0), Take("A", 1), Take("A", 2) },
                Outcome.MissingBundle, 0, "A", 2);
        }

        [Test]
        public void MaximumValuesDoNotWrap()
        {
            Check(int.MaxValue, new[] { Add("B", long.MaxValue), Add("A", 0, int.MaxValue) },
                Outcome.NoSpace, int.MaxValue, "B", long.MaxValue);
        }

        [Test]
        public void RejectsMalformedTimelineBeforeSimulation()
        {
            Check(0, new Event[0], Outcome.InvalidData);
            Check(1, null, Outcome.InvalidData);
            Check(1, new[] { Take("X", 0), Add("A", 1), Add("A", 2) }, Outcome.InvalidData);
            foreach (var bad in new[] { default(Event), Add(" ", 0), Take(" A", 0), Take("X", -1),
                Add("X", 1, 0), Add("X", 0, -1), new Event("X", 0, Kind.Pickup, 1),
                new Event("X", 0, (Kind)42) })
                Check(1, new[] { bad }, Outcome.InvalidData);
        }

        [Test]
        public void CargoGateSuppressesOperation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)128 })
            {
                var unknown = Evaluate(declared, 1, new Event[0]);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
                Assert.IsFalse(unknown.Operation.HasValue);
            }
            var incompatible = Evaluate(CargoFit.Feature.None, 1, new Event[0]);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsFalse(incompatible.Operation.HasValue);
        }

        [Test]
        public void RepeatableWithoutSortingInput()
        {
            var events = new[] { Take("A", 4), Add("A", 1) };
            var original = (Event[])events.Clone();
            Check(1, events, Outcome.Completed);
            Check(1, events, Outcome.Completed);
            Assert.AreEqual(original[0], events[0]);
            Assert.AreEqual(original[1], events[1]);
        }
    }
}
