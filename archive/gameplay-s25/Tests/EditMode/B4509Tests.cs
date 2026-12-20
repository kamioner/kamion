using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchestraDoors;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all dimensions in mm and route distances in metres.
    public class B4509Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DetourOrTurnBeforeEntry()
        {
            var doors = new[] { new Door("wide", 1300, 1500), new Door("gate", 900, 1500) };
            var sequence = new[] { "wide", "gate", "wide" };
            var routes = new[] { new Route("short", 7, sequence), new Route("long", 19, new[] { "wide" }) };
            var detour = Choose(Pallets, 1200, 800, 1500, 50, false, doors, routes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, detour.Verdict);
            Assert.AreEqual(Outcome.Planned, detour.Status);
            Assert.AreEqual("long", detour.Plan.RouteId);
            Assert.AreEqual(19, detour.Plan.Metres);
            Assert.AreEqual(false, detour.Plan.QuarterTurn);

            var direct = Choose(Pallets | CargoFit.Feature.Refrigeration, 1200, 800, 1500, 50, true, doors, routes);
            Assert.AreEqual("short", direct.Plan.RouteId);
            Assert.AreEqual(7, direct.Plan.Metres);
            Assert.AreEqual(true, direct.Plan.QuarterTurn);
            Assert.AreEqual("short", routes[0].Id);
            Assert.AreEqual("gate", sequence[1]);
            sequence[1] = "changed";
            Assert.AreEqual("wide", direct.Plan.DoorIds[0]);
            Assert.AreEqual("gate", direct.Plan.DoorIds[1]);
            Assert.AreEqual("wide", direct.Plan.DoorIds[2]);
        }

        [Test]
        public void OrdinalTieAndNoUnnecessaryTurn()
        {
            var doors = new[] { new Door("d", 1200, 1500) };
            var a = new Route("a", 9, new[] { "d" });
            var z = new Route("Z", 9, new[] { "d" });
            foreach (var routes in new[] { new[] { a, z }, new[] { z, a } })
            {
                var result = Choose(Pallets, 1200, 800, 1500, 0, true, doors, routes);
                Assert.AreEqual("Z", result.Plan.RouteId);
                Assert.AreEqual(false, result.Plan.QuarterTurn);
            }
        }

        [Test]
        public void ClearanceAndHeightAreHardLimits()
        {
            void Blocked(int width, int height, int margin)
            {
                var result = Choose(Pallets, 1200, 800, 1500, margin, true,
                    new[] { new Door("d", width, height) }, new[] { new Route("r", 1, new[] { "d" }) });
                Assert.AreEqual(Outcome.NoRoute, result.Status);
                Assert.AreEqual(null, result.Plan);
            }
            Blocked(899, 1500, 50);
            Blocked(1300, 1499, 50);
            Blocked(int.MaxValue, 1500, int.MaxValue);
            Assert.AreEqual(Outcome.NoRoute, Choose(Pallets, 1, 1, 1, 0, false, new Door[0], new Route[0]).Status);
        }

        [Test]
        public void CargoVerdictPrecedesGeometry()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Choose(declared, 0, 0, 0, -1, false, null, null);
                Assert.AreEqual(expected, result.Verdict);
                Assert.AreEqual(Outcome.NotEvaluated, result.Status);
                Assert.AreEqual(null, result.Plan);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidDefinitionsInvalidateWholeScenario()
        {
            var d = new Door("d", 10, 10);
            var r = new Route("r", 1, new[] { "d" });
            void Invalid(Door[] doors, Route[] routes, int margin = 0, int width = 1)
            {
                var result = Choose(Pallets, width, 1, 1, margin, false, doors, routes);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.Plan);
            }
            var ds = new[] { d };
            var rs = new[] { r };
            Invalid(null, rs);
            Invalid(ds, null);
            Invalid(ds, rs, -1);
            Invalid(ds, rs, 0, 0);
            Invalid(new[] { d, d }, rs);
            Invalid(new[] { d, new Door(" ", 1, 1) }, rs);
            Invalid(new[] { new Door("d", 1, 0) }, rs);
            Invalid(ds, new[] { r, r });
            Invalid(ds, new[] { r, new Route("", 1, r.DoorIds) });
            Invalid(ds, new[] { new Route("x", 0, r.DoorIds) });
            Invalid(ds, new[] { new Route("x", 1, new string[0]) });
            Invalid(ds, new[] { new Route("x", 1, new[] { "d", "missing" }) }, 10);
        }
    }
}
