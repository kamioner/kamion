using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashRearUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional clubs and pallet IDs, ordered from the rear doors.
    public class B10611Tests
    {
        const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        [Test]
        public void RoutePreservesPhysicalOrderAndInput()
        {
            var load = new[] { new Pallet("z", "B"), new Pallet("y", "A"),
                new Pallet("b", "C"), new Pallet("a", "A"), new Pallet("t", "B") };
            var rows = new[] { new Row("r", new[] { new Pallet("p", "B"), new Pallet("q", "A") }),
                new Row("R", load) };
            var route = new[] { "A", "C", "B", "A" };
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Equipment, rows, route, 2);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Success, result.Status);
                var stops = result.Stops;
                Assert.AreEqual(4, stops.Count);
                for (int i = 0; i < stops.Count; i++)
                    Assert.AreEqual(route[i], stops[i].Club);
                CollectionAssert.AreEqual(new[] { "z", "b", "p" }, stops[0].Temporary);
                CollectionAssert.AreEqual(new[] { "y", "a", "q" }, stops[0].Delivered);
                CollectionAssert.AreEqual(new[] { "z" }, stops[1].Temporary);
                CollectionAssert.AreEqual(new[] { "b" }, stops[1].Delivered);
                Assert.AreEqual(0, stops[2].Temporary.Count);
                CollectionAssert.AreEqual(new[] { "z", "t", "p" }, stops[2].Delivered);
                Assert.AreEqual(0, stops[3].Delivered.Count);
                Assert.AreEqual(0, stops[3].Temporary.Count);
                Assert.AreEqual("r", rows[0].Id);
                Assert.AreEqual("y", load[1].Id);
            }
        }

        [Test]
        public void SharedBlockerUsesOneSlot()
        {
            var rows = new[] { new Row("L", new[] { new Pallet("x", "B"),
                new Pallet("1", "A"), new Pallet("2", "A") }) };
            var route = new[] { "A", "B" };
            var stops = Plan(Equipment, rows, route, 1).Stops;
            CollectionAssert.AreEqual(new[] { "x" }, stops[0].Temporary);
            CollectionAssert.AreEqual(new[] { "1", "2" }, stops[0].Delivered);
            CollectionAssert.AreEqual(new[] { "x" }, stops[1].Delivered);
            var blocked = Plan(Equipment, rows, route, 0);
            Assert.AreEqual(Outcome.Infeasible, blocked.Status);
            Assert.IsNull(blocked.Stops);
        }

        [Test]
        public void RejectsInvalidDataBeforePlanning()
        {
            var item = new Pallet("x", "A");
            var row = new Row("L", new[] { item });
            var route = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, null, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row }, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row }, route, -1).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row }, new[] { "a" }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row, row }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row, new Row("R", new[] { item }) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { new Row("L", null) }, route).Status);
            var bad = Plan(Equipment, new[] { new Row("L", new[] { new Pallet(" ", "A") }) }, route);
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.IsNull(bad.Stops);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.FitRejected, unknown.Status);
            Assert.IsNull(unknown.Stops);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitRejected, incompatible.Status);
            Assert.IsNull(incompatible.Stops);
        }
    }
}
