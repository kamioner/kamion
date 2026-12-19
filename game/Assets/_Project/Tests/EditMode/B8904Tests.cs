using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageDetour;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes and PLN grosz.
    public class B8904Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Segment Road(string id, long minutes, long fee, params (long, long)[] windows)
            => new Segment { Id = id, Minutes = minutes, FeeGrosz = fee, Closures = windows };

        private static Route Via(string id, params string[] roads)
            => new Route { Id = id, SegmentIds = roads };

        [Test]
        public void OrdersByArrivalThenTotalFeeThenOrdinalIdWithoutMutation()
        {
            var roads = new[] { Road("x", 4, 20), Road("y", 2, 5), Road("z", 6, 26),
                Road("slow", 7, 0), Road("closed", 1, 0, (10, 11)) };
            var routes = new[] { Via("a", "x", "y"), Via("Z", "x", "y"), Via("A", "z"),
                Via("B", "slow"), Via("C", "closed") };
            var first = Select(Pallets, 10, roads, routes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Cargo);
            Assert.AreEqual(Outcome.Planned, first.Status);
            Assert.AreEqual("Z", first.Choice.Value.RouteId);
            Assert.AreEqual(16L, first.Choice.Value.ArrivalMinute);
            Assert.AreEqual(25L, first.Choice.Value.CostGrosz);
            Assert.AreEqual(first, Select(Pallets, 10, roads, routes));
            Assert.AreEqual("a", routes[0].Id);
            Assert.AreEqual("x", routes[1].SegmentIds[0]);
        }

        [Test]
        public void OpensDuringApproachAndAtEntryAcrossMidnight()
        {
            var roads = new[] { Road("approach", 8, 0, (1439, 1446)),
                Road("gate", 2, 3, (1430, 1444), (1447, 1450)) };
            var routes = new[] { Via("R", "approach", "gate") };
            Assert.AreEqual(1447L, Select(Pallets, 1437, roads, routes).Choice.Value.ArrivalMinute);
            Assert.AreEqual(1446L, Select(Pallets, 1436, roads, routes).Choice.Value.ArrivalMinute);
            var early = Select(Pallets, 1435, roads, routes);
            Assert.AreEqual(Outcome.Infeasible, early.Status);
            Assert.AreEqual(false, early.Choice.HasValue);
        }

        [Test]
        public void RechecksEveryEntryWithoutWaiting()
        {
            var roads = new[] { Road("x", 3, 0, (13, 14)) };
            Assert.AreEqual(Outcome.Infeasible,
                Select(Pallets, 10, roads, new[] { Via("R", "x", "x") }).Status);
            Assert.AreEqual(Outcome.Infeasible, Select(Pallets, 10, roads, new Route[0]).Status);
        }

        [Test]
        public void ChecksCargoBeforePlanning()
        {
            var unknown = Select(null, 0, null, null);
            var incompatible = Select(CargoFit.Feature.LooseBulk, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Cargo);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Cargo);
            Assert.AreEqual(Outcome.CargoRejected, unknown.Status);
            Assert.AreEqual(Outcome.CargoRejected, incompatible.Status);
            Assert.AreEqual(false, unknown.Choice.HasValue);
            Assert.AreEqual(false, incompatible.Choice.HasValue);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndReferencesEvenAfterClosure()
        {
            var x = Road("x", 1, 0, (0, 1));
            var routes = new[] { Via("R", "x") };
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, -1, new[] { x }, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, new[] { x, x }, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, new[] { x },
                new[] { routes[0], routes[0] }).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, new[] { x },
                new[] { Via("R", "x", "missing") }).Status);
            foreach (var bad in new[] { Road("x", 0, 0), Road("x", 1, -1),
                Road("x", 1, 0, (2, 2)), Road("x", 1, 0, (-1, 2)), null })
                Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, new[] { bad }, routes).Status);
        }

        [Test]
        public void AcceptsMaximumAndRejectsOverflow()
        {
            var roads = new[] { Road("x", 1, long.MaxValue) };
            var routes = new[] { Via("R", "x") };
            Assert.AreEqual(Outcome.Planned, Select(Pallets, long.MaxValue - 1, roads, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, long.MaxValue, roads, routes).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, roads,
                new[] { Via("R", "x", "x") }).Status);
        }
    }
}
