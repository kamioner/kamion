using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GritDetour;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional delivery scenarios.
    public class B3408Tests
    {
        static Route Road(string id, long minutes, long meters = 100) =>
            new Route(id, new[] { new Segment(meters, minutes, 8000) });

        static Outcome Decide(params Route[] routes) =>
            Plan(LooseBulk, 8000, 90, 100, 120, routes).Status;

        [Test]
        public void ShortestLegalRouteWinsWithoutReordering()
        {
            var legs = new[] { new Segment(40, 8, 9000), new Segment(50, 9, 8000) };
            var routes = new[] {
                Road("fast", 10),
                new Route("short", legs),
                new Route("blocked", new[] { legs[0], new Segment(10, 4, 7999) })
            };
            var result = Plan(LooseBulk | Pallets, 8000, 90, 100, 120, routes);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual("short", result.RouteId);
            Assert.AreEqual(90L, result.Meters);
            Assert.AreEqual(107L, result.EtaMinute);
            Assert.AreEqual("fast", routes[0].Id);
            Assert.AreEqual(40L, legs[0].Meters);
        }

        [Test]
        public void EarlierArrivalThenOrdinalId()
        {
            var routes = new[] { Road("A", 12), Road("a", 11), Road("Z", 11) };
            Assert.AreEqual("Z", Plan(LooseBulk, 8000, 90, 100, 120, routes).RouteId);
            System.Array.Reverse(routes);
            Assert.AreEqual("Z", Plan(LooseBulk, 8000, 90, 100, 120, routes).RouteId);
        }

        [Test]
        public void ArrivalMustBeInsideWindow()
        {
            Assert.AreEqual(Outcome.NoRoute, Decide(Road("early", 9)));
            Assert.AreEqual(Outcome.Planned, Decide(Road("open", 10)));
            Assert.AreEqual(Outcome.NoRoute, Decide(Road("closed", 30)));
            Assert.AreEqual(Outcome.NoRoute, Decide());
        }

        [Test]
        public void ServiceMayEndAtClosing()
        {
            var routes = new[] { Road("Z", 29) };
            Assert.AreEqual(Outcome.Planned, Plan(LooseBulk, 8000, 90, 100, 120, routes, 1).Status);
            Assert.AreEqual(Outcome.NoRoute, Plan(LooseBulk, 8000, 90, 100, 120, routes, 2).Status);
        }

        [Test]
        public void CargoFitPrecedesPlanning()
        {
            var unknown = Plan(null, 8000, 90, 100, 120, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.EtaMinute);
            Assert.AreEqual(Outcome.Unknown, Plan((CargoFit.Feature)128, 8000, 90, 100, 120, null).Status);
            var incompatible = Plan(Pallets, 8000, 90, 100, 120, null);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.AreEqual(null, incompatible.RouteId);
            Assert.AreEqual(Outcome.InvalidInput, Plan(LooseBulk, 8000, 90, 100, 120, null).Status);
        }

        [Test]
        public void InvalidRouteDataRejectsWholeScenario()
        {
            var valid = Road("A", 10);
            Assert.AreEqual(Outcome.InvalidInput, Decide(valid, valid));
            Assert.AreEqual(Outcome.InvalidInput, Decide(Road(" ", 10)));
            Assert.AreEqual(Outcome.InvalidInput, Decide(Road(null, 10)));
            Assert.AreEqual(Outcome.InvalidInput, Decide(new Route("A", null)));
            Assert.AreEqual(Outcome.InvalidInput, Decide(new Route("A", new Segment[0])));
            Assert.AreEqual(Outcome.InvalidInput, Decide(Road("A", -1)));
            Assert.AreEqual(Outcome.InvalidInput, Decide(Road("A", 10, -1)));
            Assert.AreEqual(Outcome.InvalidInput, Decide(valid, new Route("B", new[] {
                new Segment(1, 1, 7999), new Segment(1, 1, -1) })));
        }

        [Test]
        public void InvalidScenarioValues()
        {
            var routes = new[] { Road("A", 10) };
            Assert.AreEqual(Outcome.InvalidInput, Plan(LooseBulk, -1, 90, 100, 120, routes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(LooseBulk, 8000, -1, 100, 120, routes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(LooseBulk, 8000, 90, -1, 120, routes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(LooseBulk, 8000, 90, 120, 120, routes).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(LooseBulk, 8000, 90, 100, 120, routes, -1).Status);
        }

        [Test]
        public void OverflowIsInvalid()
        {
            Assert.AreEqual(Outcome.InvalidInput, Decide(Road("A", long.MaxValue)));
            Assert.AreEqual(Outcome.InvalidInput, Decide(new Route("B", new[] {
                new Segment(long.MaxValue, 5, 8000), new Segment(1, 5, 8000) })));
            Assert.AreEqual(Outcome.InvalidInput,
                Plan(LooseBulk, 8000, 90, 100, 120, new[] { Road("A", 10) }, long.MaxValue).Status);
        }
    }
}
