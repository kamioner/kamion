using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.WindowRackGate;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loaded envelope, margins, distances and clearances.
    public class B4607Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Result Plan(params Route[] routes) => Evaluate(Pallets | CargoFit.Feature.Refrigeration,
            2500, 4000, 100, 50, routes);

        [Test]
        public void ExactFitAndOrdinalTiesPreserveInputs()
        {
            var gates = new[] { new Clearance("entry", 2700, 4050) };
            var routes = new[] {
                new Route("long", 900, gates), new Route("a", 700, gates),
                new Route("short", 100, new Clearance("bridge", 2700, 4049)),
                new Route("Z", 700, gates), new Route("last", 800, gates)
            };
            var result = Plan(routes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(700, result.ShortestMetres);
            Assert.AreEqual(2, result.ShortestIds.Count);
            Assert.AreEqual("Z", result.ShortestIds[0]);
            Assert.AreEqual("a", result.ShortestIds[1]);
            Assert.AreEqual(1, result.Rejected.Count);
            Assert.AreEqual(("short", "bridge", Obstacle.TooLow), result.Rejected[0]);
            Assert.AreEqual("long", routes[0].Id);
            Assert.AreEqual("a", routes[1].Id);
            Assert.AreEqual(2700, gates[0].WidthMm);
        }

        [Test]
        public void FirstObstaclePerRouteInTravelOrder()
        {
            var gates = new[] { new Clearance("ok", 2800, 4100),
                new Clearance("z", 2699, 4050), new Clearance("a", 2700, 4000) };
            var result = Plan(new Route("west", 50, gates),
                new Route("east", 20, new Clearance("arch", 2699, 4049)));
            Assert.AreEqual(Outcome.NoPassableRoute, result.Status);
            Assert.AreEqual(null, result.ShortestMetres);
            Assert.AreEqual(0, result.ShortestIds.Count);
            Assert.AreEqual(2, result.Rejected.Count);
            Assert.AreEqual(("west", "z", Obstacle.TooNarrow), result.Rejected[0]);
            Assert.AreEqual(("east", "arch", Obstacle.TooNarrowAndLow), result.Rejected[1]);
            Assert.AreEqual("z", gates[1].Id);
        }

        [Test]
        public void MissingMeasurementsNeverConfirmPassage()
        {
            var result = Plan(new Route("A", 10, new Clearance("x", null, 4050)),
                new Route("B", 11, new Clearance("y", 2700, null)),
                new Route("C", 12, new Clearance("z", null, null)),
                new Route("D", 13, new Clearance("d", 3000, 4100)));
            Assert.AreEqual(3, result.Rejected.Count);
            Assert.AreEqual(Obstacle.Unknown, result.Rejected[0].Reason);
            Assert.AreEqual(Obstacle.Unknown, result.Rejected[1].Reason);
            Assert.AreEqual(Obstacle.Unknown, result.Rejected[2].Reason);
            Assert.AreEqual("D", result.ShortestIds[0]);
        }

        [Test]
        public void CargoVerdictPrecedesGeometry()
        {
            var unknown = Evaluate(null, 0, 0, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(0, unknown.ShortestIds.Count);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Evaluate((CargoFit.Feature)9, 1, 1, 0, 0, null).Fit);
            var incompatible = Evaluate(CargoFit.Feature.None, 1, 1, 0, 0, new[] { new Route("r", 1) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, incompatible.Status);
            Assert.AreEqual(null, incompatible.ShortestMetres);
            Assert.AreEqual(0, incompatible.Rejected.Count);
        }

        [Test]
        public void InvalidDefinitionsDiscardPartialPlan()
        {
            var valid = new Route("a", 1);
            var gate = new Clearance("x", 1, 1);
            Assert.AreEqual(Outcome.InvalidData, Plan(null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new Route(" ", 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(valid, valid).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new Route("r", 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new Route("r", 1, null)).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new Route("r", 1, new Clearance("", 1, 1))).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new Route("r", 1, new Clearance("x", 0, 1))).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new Route("r", 1, new Clearance("x", 1, -1))).Status);
            var duplicate = Plan(valid, new Route("b", 2, gate, gate));
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.AreEqual(0, duplicate.ShortestIds.Count);
            Assert.AreEqual(0, duplicate.Rejected.Count);
        }

        [Test]
        public void BoundsAndOverflow()
        {
            const int max = int.MaxValue;
            var routes = new[] { new Route("r", max, new Clearance("x", max, max)) };
            Assert.AreEqual(Outcome.Planned, Evaluate(Pallets, max, max, 0, 0, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 1, 1, max, 0, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 1, max, 0, 1, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 0, 1, 0, 0, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 1, -1, 0, 0, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 1, 1, -1, 0, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 1, 1, 0, -1, routes).Status);
            Assert.AreEqual(Outcome.NoPassableRoute, Plan().Status);
            Assert.AreEqual(Outcome.Planned, Plan(new Route("open", 1)).Status);
        }
    }
}
