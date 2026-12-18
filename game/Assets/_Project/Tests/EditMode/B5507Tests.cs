using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.GlassArtGate;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario dimensions and distances in mm.
    public class B5507Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static (string, int, IReadOnlyList<string>) Route(string id, int length, params string[] ids)
            => (id, length, ids);

        static Gate.Result Plan(params (string, int, IReadOnlyList<string>)[] routes)
            => Gate.Choose(Pallets, 800, 1800, 50, 20, new[]
            {
                ("gate", 3000, 3000), ("exact", 900, 1820),
                ("low", 2000, 1819), ("narrow", 899, 3000)
            }, routes);

        [Test]
        public void ShortestFeasibleAndFirstObstaclePerRoute()
        {
            var result = Plan(Route("front", 1000, "gate", "low", "narrow"),
                Route("a", 9000, "gate"), Route("back", 2000, "narrow", "low"),
                Route("side", 5000, "exact"));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Gate.Outcome.Selected, result.Status);
            Assert.AreEqual("side", result.RouteId);
            Assert.AreEqual(2, result.Obstacles.Count);
            Assert.AreEqual(("front", "low"), result.Obstacles[0]);
            Assert.AreEqual(("back", "narrow"), result.Obstacles[1]);
        }

        [Test]
        public void CannotRotateThroughLowOpening()
        {
            var result = Plan(Route("front", 1000, "gate", "low"));
            Assert.AreEqual(Gate.Outcome.Blocked, result.Status);
            Assert.AreEqual(null, result.RouteId);
            Assert.AreEqual(("front", "low"), result.Obstacles[0]);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutSortingInput()
        {
            var ids = new[] { "gate", "exact" };
            var routes = new[] { Route("a", 1000, ids), Route("Z", 1000, "exact") };
            Assert.AreEqual("Z", Plan(routes).RouteId);
            Assert.AreEqual("Z", Plan(routes).RouteId);
            Assert.AreEqual("Z", Plan(routes[1], routes[0]).RouteId);
            Assert.AreEqual("a", routes[0].Item1);
            Assert.AreEqual("gate", ids[0]);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            void Check(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Gate.Choose(declared, 0, 0, 0, 0, null, null);
                Assert.AreEqual(expected, result.Verdict);
                Assert.AreEqual(null, result.Status);
                Assert.AreEqual(null, result.RouteId);
                Assert.AreEqual(null, result.Obstacles);
            }
            Check(null, CargoFit.Verdict.Unknown);
            Check((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Check(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidRoutesDiscardPartialResults()
        {
            Assert.AreEqual(Gate.Outcome.InvalidData, Plan().Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Plan(Route("x", 1)).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Plan(Route(" ", 1, "gate")).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Plan(Route("x", 0, "gate")).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Plan(Route("x", 1, "gate"), Route("x", 2, "low")).Status);
            var result = Plan(Route("ok", 1, "gate"), Route("bad", 2, "low", "missing"));
            Assert.AreEqual(Gate.Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RouteId);
            Assert.AreEqual(null, result.Obstacles);
        }

        [Test]
        public void InvalidDimensionsAndDefinitions()
        {
            var routes = new[] { Route("r", 1, "p") };
            var p = ("p", 1, 1);
            Assert.AreEqual(Gate.Outcome.InvalidData, Gate.Choose(Pallets, 1, 1, 0, 0, new[] { p, p }, routes).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Gate.Choose(Pallets, 1, 1, 0, 0, new[] { ("p", 0, 1) }, routes).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Gate.Choose(Pallets, 0, 1, 0, 0, new[] { p }, routes).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Gate.Choose(Pallets, 1, 1, -1, 0, new[] { p }, routes).Status);
            Assert.AreEqual(Gate.Outcome.InvalidData, Gate.Choose(Pallets, 1, 1, 0, -1, new[] { p }, routes).Status);
        }

        [Test]
        public void ClearanceCannotWrap()
        {
            const int max = int.MaxValue;
            var routes = new[] { Route("r", max, "p") };
            var passages = new[] { ("p", max, max) };
            Assert.AreEqual(Gate.Outcome.Selected, Gate.Choose(Pallets, max, max, 0, 0, passages, routes).Status);
            Assert.AreEqual(Gate.Outcome.Blocked, Gate.Choose(Pallets, max, max, 1, 0, passages, routes).Status);
            Assert.AreEqual(Gate.Outcome.Blocked, Gate.Choose(Pallets, max, max, 0, 1, passages, routes).Status);
        }
    }
}
