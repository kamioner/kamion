using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.JudoRearUnload;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public class B10511Tests
    {
        private const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        [Test]
        public void RouteOrderAndRestoredRowsAreRepeatable()
        {
            var rows = new[]
            {
                ("a", new[] { new Pallet("x", "B"), new Pallet("y", "Z") }),
                ("Z", new[] { new Pallet("q", "A"), new Pallet("p", "B"),
                    new Pallet("d", "Z"), new Pallet("c", "A") })
            };
            var route = new[] { "Z", "B", "A", "A" };
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Equipment, rows, route);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Outcome.Success, result.Status);
                var stops = result.Stops;
                Assert.AreEqual(4, stops.Count);
                Assert.AreEqual("Z", stops[0].HallId);
                Assert.AreEqual(new[] { "q", "p", "x" }, stops[0].Temporary);
                Assert.AreEqual(new[] { "d", "y" }, stops[0].Delivered);
                Assert.AreEqual("B", stops[1].HallId);
                Assert.AreEqual(new[] { "q" }, stops[1].Temporary);
                Assert.AreEqual(new[] { "p", "x" }, stops[1].Delivered);
                Assert.AreEqual("A", stops[2].HallId);
                Assert.AreEqual(0, stops[2].Temporary.Count);
                Assert.AreEqual(new[] { "q", "c" }, stops[2].Delivered);
                Assert.AreEqual("A", stops[3].HallId);
                Assert.AreEqual(0, stops[3].Temporary.Count);
                Assert.AreEqual(0, stops[3].Delivered.Count);
            }
            Assert.AreEqual("a", rows[0].Item1);
            Assert.AreEqual("d", rows[1].Item2[2].Id);
            Assert.AreEqual(new[] { "Z", "B", "A", "A" }, route);
        }

        [Test]
        public void SharedBlockerIsMovedOnce()
        {
            var row = new[] { new Pallet("z", "B"), new Pallet("b", "A"), new Pallet("a", "A") };
            var stops = Plan(Equipment, new[] { ("R", row) }, new[] { "A", "B" }).Stops;
            Assert.AreEqual(new[] { "z" }, stops[0].Temporary);
            Assert.AreEqual(new[] { "b", "a" }, stops[0].Delivered);
            Assert.AreEqual(0, stops[1].Temporary.Count);
            Assert.AreEqual(new[] { "z" }, stops[1].Delivered);
        }

        [Test]
        public void InvalidDataTakesPriorityOverMissingDestination()
        {
            var route = new[] { "A" };
            var row = new[] { new Pallet("p", "B") };
            var duplicate = Plan(Equipment, new[] { ("r", row), ("s", row) }, route);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.AreEqual(null, duplicate.Stops);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { ("r", row), ("r", new Pallet[0]) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { (" ", row) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { ("r", new Pallet[1]) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { ("r", row) }, new[] { "" }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, null, route).Status);
        }

        [Test]
        public void MissingHallMakesDeliveryInfeasible()
        {
            var rows = new[] { ("r", new[] { new Pallet("p", "A") }) };
            var result = Plan(Equipment, rows, new[] { "a" });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(null, result.Stops);
        }

        [Test]
        public void EquipmentIsCheckedFirst()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(null, unknown.Stops);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Outcome.NotEvaluated, incompatible.Status);
            Assert.AreEqual(null, incompatible.Stops);
        }
    }
}
