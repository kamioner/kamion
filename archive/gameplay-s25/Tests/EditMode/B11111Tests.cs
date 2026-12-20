using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsRearUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional venues and pallets.
    public class B11111Tests
    {
        private const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        private static (string Id, IReadOnlyList<(string Id, string Venue)> Pallets)
            Row(string id, params (string Id, string Venue)[] pallets) => (id, pallets);

        [Test]
        public void RestoresRowsAndKeepsRouteOrder()
        {
            var front = new[] { ("z", "B"), ("a", "C"), ("d", "A"), ("e", "B") };
            var rows = new[] { Row("b", ("x", "C"), ("y", "A")), Row("Z", front) };
            var route = new[] { "A", "B", "A", "C" };
            var result = Plan(Equipment, rows, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            var stops = result.Stops;
            Assert.AreEqual(4, stops.Count);
            Assert.AreEqual("A", stops[0].Venue);
            Assert.AreEqual(new[] { "z", "a", "x" }, stops[0].Temporary);
            Assert.AreEqual(new[] { "d", "y" }, stops[0].Delivered);
            Assert.AreEqual("B", stops[1].Venue);
            Assert.AreEqual(new[] { "a" }, stops[1].Temporary);
            Assert.AreEqual(new[] { "z", "e" }, stops[1].Delivered);
            Assert.AreEqual("A", stops[2].Venue);
            Assert.AreEqual(0, stops[2].Temporary.Count);
            Assert.AreEqual(0, stops[2].Delivered.Count);
            Assert.AreEqual("C", stops[3].Venue);
            Assert.AreEqual(0, stops[3].Temporary.Count);
            Assert.AreEqual(new[] { "a", "x" }, stops[3].Delivered);
            var again = Plan(Equipment, rows, route);
            for (int i = 0; i < stops.Count; i++)
            {
                Assert.AreEqual(stops[i].Venue, again.Stops[i].Venue);
                Assert.AreEqual(stops[i].Temporary, again.Stops[i].Temporary);
                Assert.AreEqual(stops[i].Delivered, again.Stops[i].Delivered);
            }
            Assert.AreEqual(new[] { ("z", "B"), ("a", "C"), ("d", "A"), ("e", "B") }, front);
            Assert.AreEqual("b", rows[0].Id);
            Assert.AreEqual(new[] { "A", "B", "A", "C" }, route);
        }

        [Test]
        public void SharedBlockerIsLiftedOnce()
        {
            var rows = new[] { Row("R", ("p", "B"), ("q", "A"), ("r", "A")) };
            var stops = Plan(Equipment, rows, new[] { "A", "B" }).Stops;
            Assert.AreEqual(new[] { "p" }, stops[0].Temporary);
            Assert.AreEqual(new[] { "q", "r" }, stops[0].Delivered);
            Assert.AreEqual(new[] { "p" }, stops[1].Delivered);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var route = new[] { "A" };
            var row = Row("R", ("p", "A"));
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, null, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row }, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row, Row("R") }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { Row(" ") }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { Row("R", null) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { Row("R", ("", "A")) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { Row("R", ("p", " ")) }, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { row }, new[] { "" }).Status);
            var duplicate = Plan(Equipment, new[] { row, Row("S", ("p", "A")) }, route);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Stops);
        }

        [Test]
        public void MissingVisitMakesRouteInfeasible()
        {
            var result = Plan(Equipment, new[] { Row("R", ("p", "A")) }, new[] { "a" });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Stops);
        }

        [Test]
        public void EquipmentIsCheckedFirst()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.EquipmentRejected, unknown.Status);
            Assert.IsNull(unknown.Stops);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.EquipmentRejected, incompatible.Status);
            Assert.IsNull(incompatible.Stops);
        }
    }
}
