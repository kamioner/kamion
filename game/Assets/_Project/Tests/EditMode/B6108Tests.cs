using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FossilTourDoors;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions and distances in mm.
    public class B6108Tests
    {
        static readonly (string, int, int)[] Doors =
            { ("entry", 950, 2100), ("low", 2200, 2049), ("narrow", 949, 2300) };

        static Result Run(params Route[] routes) =>
            Choose(CargoFit.Feature.Pallets, 900, 2000, 50, 50, Doors, routes).Operation;

        [Test]
        public void ShortLowPassageFailsAndExactFitWins()
        {
            var result = Run(new Route("shortcut", 1000, "low"),
                new Route("long", 5000, "entry"), new Route("hall", 3000, "entry", "entry"));
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("hall", result.RouteId);
            Assert.AreEqual(1, result.Blocked.Count);
            Assert.AreEqual(("shortcut", "low"), result.Blocked[0]);
        }

        [Test]
        public void FirstBlockersFollowBothInputOrders()
        {
            var result = Run(new Route("z", 3000, "entry", "narrow", "low"),
                new Route("a", 1000, "low", "narrow"));
            Assert.AreEqual(Outcome.NoRoute, result.Status);
            Assert.IsNull(result.RouteId);
            Assert.AreEqual(2, result.Blocked.Count);
            Assert.AreEqual(("z", "narrow"), result.Blocked[0]);
            Assert.AreEqual(("a", "low"), result.Blocked[1]);
            Assert.AreEqual(Outcome.NoRoute, Run().Status);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReordering()
        {
            var ids = new[] { "narrow", "entry" };
            var routes = new[] { new Route("a", 2000, "entry"), new Route("Z", 2000, "entry"),
                new Route("b", 1000, ids) };
            for (int i = 0; i < 2; i++)
            {
                var result = Run(routes);
                Assert.AreEqual("Z", result.RouteId);
                Assert.AreEqual(("b", "narrow"), result.Blocked[0]);
                Assert.AreEqual("a", routes[0].Id);
                Assert.AreEqual("narrow", ids[0]);
            }
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[]
                { null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var check = Choose(declared, 0, 0, 0, 0, null, null);
                Assert.AreEqual(CargoFit.Check(CargoFit.Feature.Pallets, declared).Status, check.Fit);
                Assert.IsNull(check.Operation);
            }
            var ok = Choose(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                950, 2100, 0, 0, Doors, new[] { new Route("r", 1, "entry") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, ok.Fit);
            Assert.AreEqual("r", ok.Operation.RouteId);
        }

        [Test]
        public void InvalidRouteDiscardsPartialResults()
        {
            var valid = new Route("r", 1, "entry");
            foreach (var bad in new[] { valid, new Route(" ", 1, "entry"),
                new Route("s", 0, "entry"), new Route("s", 1), new Route("s", 1, null),
                new Route("s", 1, "low", "missing"), new Route("s", 1, " ") })
            {
                var result = Run(valid, new Route("blocked", 2, "low"), bad);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.RouteId);
                Assert.AreEqual(0, result.Blocked.Count);
            }
            Assert.AreEqual(Outcome.InvalidData, Run(null).Status);
        }

        [Test]
        public void InvalidCatalogAndDimensions()
        {
            var routes = new[] { new Route("r", 1, "entry") };
            const CargoFit.Feature pallets = CargoFit.Feature.Pallets;
            foreach (var extra in new[] { Doors[0], ("", 1, 1), ("x", 0, 1), ("x", 1, -1) })
                Assert.AreEqual(Outcome.InvalidData,
                    Choose(pallets, 1, 1, 0, 0, new[] { Doors[0], extra }, routes).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(pallets, 1, 1, 0, 0, null, routes).Operation.Status);
            foreach (var (w, h, x, y) in new[] { (0, 1, 0, 0), (1, -1, 0, 0),
                (1, 1, -1, 0), (1, 1, 0, -1), (int.MaxValue, 1, 1, 0), (1, int.MaxValue, 0, 1) })
                Assert.AreEqual(Outcome.InvalidData,
                    Choose(pallets, w, h, x, y, Doors, routes).Operation.Status);
        }
    }
}
