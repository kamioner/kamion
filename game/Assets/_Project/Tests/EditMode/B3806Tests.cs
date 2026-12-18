using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardPressAccess;

namespace Game.Tests
{
    // WORKING_VALUE: fixture IDs, row numbers and routes.
    public sealed class B3806Tests
    {
        private const CargoFit.Feature Vehicle = CargoFit.Feature.Pallets;

        [Test]
        public void RestoresBlockersAndSkipsDeliveredPallets()
        {
            var load = new[]
            {
                new Pallet("a", "C", 0), new Pallet("Z", "C", 0),
                new Pallet("first", "A", 0), new Pallet("mid", "B", 1),
                new Pallet("last", "A", 2), new Pallet("side", "C", 2),
                new Pallet("back", "B", 3), new Pallet("tail", "C", 4)
            };
            var route = new[] { "A", "A", "B", "C" };
            var original = (Pallet[])load.Clone();
            var plan = Plan(Vehicle | CargoFit.Feature.Refrigeration, load, route);
            Assert.AreEqual(Outcome.Success, plan.Status);
            Assert.AreEqual(4, plan.Stops.Count);
            for (int i = 0; i < route.Length; i++)
                Assert.AreEqual(route[i], plan.Stops[i].Destination);
            CollectionAssert.AreEqual(new[] { "Z", "a", "mid" }, plan.Stops[0].Temporary);
            CollectionAssert.AreEqual(Array.Empty<string>(), plan.Stops[1].Temporary);
            CollectionAssert.AreEqual(new[] { "Z", "a", "side" }, plan.Stops[2].Temporary);
            CollectionAssert.AreEqual(Array.Empty<string>(), plan.Stops[3].Temporary);
            CollectionAssert.AreEqual(original, load);
            CollectionAssert.AreEqual(new[] { "A", "A", "B", "C" }, route);
        }

        [Test]
        public void VehicleGatePrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Plan(null, null, null).Status);
            Assert.AreEqual(Outcome.Unknown, Plan((CargoFit.Feature)(-1), null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Plan(CargoFit.Feature.None, null, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Vehicle, null, null).Status);
        }

        [Test]
        public void RejectsUnknownPointWithoutPartialPlan()
        {
            var plan = Plan(Vehicle, new[] { new Pallet("1", "A", 0) }, new[] { "A", "a" });
            Assert.AreEqual(Outcome.InvalidData, plan.Status);
            Assert.AreEqual(0, plan.Stops.Count);
        }

        [Test]
        public void MissingDeliveryIsUnsolvable()
        {
            var load = new[] { new Pallet("1", "A", 0), new Pallet("2", "B", 0) };
            var plan = Plan(Vehicle, load, new[] { "A", "A" });
            Assert.AreEqual(Outcome.NoSolution, plan.Status);
            Assert.AreEqual(0, plan.Stops.Count);
            Assert.AreEqual(Outcome.NoSolution, Plan(Vehicle, load, Array.Empty<string>()).Status);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndEvents()
        {
            var route = new[] { "A" };
            var load = new[] { new Pallet("1", "A", 0) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Vehicle, load, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Vehicle, null, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Vehicle, load, new string[] { null }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Vehicle, load, new[] { " " }).Status);
            foreach (var bad in new[]
            {
                new Pallet("1", "B", 2), new Pallet(" ", "A", 1),
                new Pallet(null, "A", 1), new Pallet("2", "", 0),
                new Pallet("2", null, 0), new Pallet("2", "A", -1)
            })
                Assert.AreEqual(Outcome.InvalidData, Plan(Vehicle, new[] { load[0], bad }, route).Status);
        }

        [Test]
        public void HandlesSparseRowsWithoutIncrementingDepth()
        {
            var load = new[] { new Pallet("x", "B", 0), new Pallet("X", "A", int.MaxValue) };
            var plan = Plan(Vehicle, load, new[] { "A", "B" });
            Assert.AreEqual(Outcome.Success, plan.Status);
            CollectionAssert.AreEqual(new[] { "x" }, plan.Stops[0].Temporary);
        }

        [Test]
        public void EmptyTripNeedsNoStops()
        {
            var plan = Plan(Vehicle, Array.Empty<Pallet>(), Array.Empty<string>());
            Assert.AreEqual(Outcome.Success, plan.Status);
            Assert.AreEqual(0, plan.Stops.Count);
        }
    }
}
