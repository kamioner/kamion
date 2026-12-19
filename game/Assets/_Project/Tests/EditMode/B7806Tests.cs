using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet IDs and routes.
    public class B7806Tests
    {
        private const CargoFit.Feature Ready = CargoFit.Feature.Pallets;

        [Test]
        public void SharedBlockerCountsOnceAndReturnsForNextStop()
        {
            var row = new[] { new Pallet("z", "C"), new Pallet("1", "B"),
                new Pallet("a", "C"), new Pallet("2", "B"), new Pallet("3", "A") };
            var route = new[] { "B", "A", "C" };
            var plan = Plan(Ready | CargoFit.Feature.Refrigeration, row, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            Assert.AreEqual(3, plan.Stops.Count);
            var first = plan.Stops[0];
            Assert.AreEqual("B", first.Id);
            Assert.AreEqual(2, first.TemporaryCount);
            CollectionAssert.AreEqual(new[] { "z", "a" }, first.TemporaryIds);
            CollectionAssert.AreEqual(new[] { "z", "a", "3" }, first.RemainingIds);
            Assert.AreEqual("A", plan.Stops[1].Id);
            CollectionAssert.AreEqual(first.TemporaryIds, plan.Stops[1].TemporaryIds);
            CollectionAssert.AreEqual(new[] { "z", "a" }, plan.Stops[1].RemainingIds);
            Assert.AreEqual("C", plan.Stops[2].Id);
            Assert.AreEqual(0, plan.Stops[2].TemporaryCount);
            Assert.AreEqual(0, plan.Stops[2].RemainingIds.Count);
        }

        [Test]
        public void EmptyAndDoorDeliveriesNeedNoTemporaryRemoval()
        {
            var stops = Plan(Ready, new[] { new Pallet("p", "A"), new Pallet("P", "a") },
                new[] { "X", "A", "a" }).Stops;
            Assert.AreEqual(0, stops[0].TemporaryCount);
            CollectionAssert.AreEqual(new[] { "p", "P" }, stops[0].RemainingIds);
            Assert.AreEqual(0, stops[1].TemporaryCount);
            CollectionAssert.AreEqual(new[] { "P" }, stops[1].RemainingIds);
            Assert.AreEqual(0, Plan(Ready, Array.Empty<Pallet>(), Array.Empty<string>()).Stops.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Stops);
            var unsupported = Plan((CargoFit.Feature)128, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Stops);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Stops);
        }

        [Test]
        public void RejectsUnknownDestinationAndInvalidDefinitions()
        {
            var route = new[] { "A" };
            var p = new Pallet("p", "A");
            Assert.Throws<ArgumentException>(() => Plan(Ready, new[] { p, new Pallet("q", "a") }, route));
            Assert.Throws<ArgumentException>(() => Plan(Ready, new[] { new Pallet("p", null) }, route));
            Assert.Throws<ArgumentException>(() => Plan(Ready, new[] { p, p }, route));
            Assert.Throws<ArgumentException>(() => Plan(Ready, new[] { new Pallet(" ", "A") }, route));
            Assert.Throws<ArgumentException>(() => Plan(Ready, new[] { p }, new[] { "A", "A" }));
            Assert.Throws<ArgumentException>(() => Plan(Ready, new[] { p }, new[] { "A", " " }));
            Assert.Throws<ArgumentNullException>(() => Plan(Ready, null, route));
            Assert.Throws<ArgumentNullException>(() => Plan(Ready, new[] { p }, null));
        }

        [Test]
        public void RepeatableWithoutMutatingOrRetainingInputs()
        {
            var row = new[] { new Pallet("z", "Y"), new Pallet("a", "X") };
            var route = new[] { "X", "Y" };
            var copy = (Pallet[])row.Clone();
            var first = Plan(Ready, row, route).Stops;
            var second = Plan(Ready, row, route).Stops;
            CollectionAssert.AreEqual(copy, row);
            CollectionAssert.AreEqual(new[] { "X", "Y" }, route);
            row[0] = default;
            route[0] = "Z";
            Assert.AreEqual("X", first[0].Id);
            CollectionAssert.AreEqual(new[] { "z" }, first[0].RemainingIds);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Id, second[i].Id);
                CollectionAssert.AreEqual(first[i].TemporaryIds, second[i].TemporaryIds);
                CollectionAssert.AreEqual(first[i].RemainingIds, second[i].RemainingIds);
            }
        }
    }
}
