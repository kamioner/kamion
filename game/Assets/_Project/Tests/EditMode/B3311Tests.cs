using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryReturnLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet IDs, branch IDs and capacities.
    public class B3311Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] Empty = Array.Empty<string>();

        [Test]
        public void FullTrailerAcceptsReturnAfterDelivery()
        {
            var initial = new[] { "B", "A" };
            var deliveries = new[] { "A" };
            var pickups = new[] { "C" };
            var stops = new[] { new Stop("F", deliveries, pickups) };
            var r = Check(Pallets, 2, initial, stops);
            Assert.AreEqual(Outcome.Success, r.Status);
            Assert.AreEqual(2, r.Peak);
            Assert.AreEqual("B,A", string.Join(",", initial));
            Assert.AreEqual("A", deliveries[0]);
            Assert.AreEqual("C", pickups[0]);
        }

        [Test]
        public void PeakSurvivesLaterUnloading()
        {
            var stops = new[] {
                new Stop("Z", Empty, new[] { "A", "a" }),
                new Stop("A", new[] { "a" }, Empty)
            };
            var r = Check(Pallets, int.MaxValue, new[] { "B" }, stops);
            Assert.AreEqual(Outcome.Success, r.Status);
            Assert.AreEqual(3, r.Peak);
        }

        [Test]
        public void FirstOverloadCountsEntirePickup()
        {
            var stops = new[] {
                new Stop("F", Empty, new[] { "A" }),
                new Stop("Z", Empty, new[] { "B", "C", "D" }),
                new Stop("A", Empty, new[] { "E" })
            };
            var r = Check(Pallets, 2, Empty, stops);
            Assert.AreEqual(Outcome.OverCapacity, r.Status);
            Assert.AreEqual("Z", r.StopId);
            Assert.AreEqual(2, r.Excess);
        }

        [Test]
        public void DepartureCanAlreadyBeOverCapacity()
        {
            var r = Check(Pallets, 0, new[] { "A" }, Array.Empty<Stop>());
            Assert.AreEqual(Outcome.OverCapacity, r.Status);
            Assert.AreEqual(null, r.StopId);
            Assert.AreEqual(1, r.Excess);
        }

        [Test]
        public void CannotDeliverFromUpcomingPickup()
        {
            var stops = new[] { new Stop("F", new[] { "A" }, new[] { "A" }) };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, Empty, stops).Status);
        }

        [Test]
        public void RejectsDuplicateAndBlankIds()
        {
            var initial = new[] { "A" };
            var duplicate = new[] { new Stop("F", Empty, initial) };
            var blank = new[] { new Stop(" ", Empty, Empty) };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 2, initial, duplicate).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 2, initial, blank).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 2, new[] { "" }, duplicate).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 2, new[] { "A", "A" }, duplicate).Status);
        }

        [Test]
        public void ChecksCapacityAndMissingLists()
        {
            var route = Array.Empty<Stop>();
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, -1, Empty, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 0, null, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 0, Empty, null).Status);
            Assert.AreEqual(Outcome.Success, Check(Pallets, 0, Empty, route).Status);
        }

        [Test]
        public void CargoFitGatesSimulation()
        {
            Assert.AreEqual(Outcome.Unknown, Check(null, -1, null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Check(CargoFit.Feature.None, -1, null, null).Status);
            Assert.AreEqual(Outcome.Success, Check(Pallets, 1, Empty, Array.Empty<Stop>()).Status);
        }
    }
}
