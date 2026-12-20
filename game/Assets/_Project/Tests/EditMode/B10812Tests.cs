using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IcefishSpareAugers;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional warehouse data, continuous simulation minutes.
    public class B10812Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Depot(string id, long opens = 1440, long closes = 1450,
            long issue = 5, long outbound = 2000000, long travel = 8, long back = 3000000,
            long driveBack = 10, int size = 150)
            => new Warehouse(id, new[] { 120, size }, opens, closes, issue, outbound, travel, back, driveBack);

        [Test]
        public void ShortestFeasibleTripWaitsAcrossMidnight()
        {
            var routes = new[] {
                Depot("wrong", size: 130, back: 1),
                Depot("late", back: 1, driveBack: 11),
                Depot("fast", outbound: 1000000, back: 5000000, driveBack: 4),
                Depot("chosen", closes: 1445)
            };
            var result = Choose(Pallets, 150, 1430, 1455, routes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.OnTime, result.Status);
            var trip = result.Best.Value;
            Assert.AreEqual("chosen", trip.WarehouseId);
            Assert.AreEqual(5000000L, trip.DistanceMm);
            Assert.AreEqual(1438L, trip.Arrival);
            Assert.AreEqual(1440L, trip.IssueStart);
            Assert.AreEqual(1445L, trip.Departure);
            Assert.AreEqual(1455L, trip.ReturnAt);
        }

        [Test]
        public void OpeningOneMinuteLaterMissesDeadline()
        {
            var result = Choose(Pallets, 150, 1430, 1455, new[] { Depot("A", opens: 1441) });
            Assert.AreEqual(Outcome.TooLate, result.Status);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void EntireIssueMustFitWindow()
        {
            var routes = new[] { Depot("A", closes: 1444), Depot("B", travel: 20, issue: 0) };
            Assert.AreEqual(Outcome.TooLate, Choose(Pallets, 150, 1430, 1500, routes).Status);
        }

        [Test]
        public void MissingDiameterIsNoStock()
        {
            var result = Choose(Pallets, 151, 1430, 1455, new[] { Depot("A") });
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Best);
            Assert.AreEqual(Outcome.NoStock, Choose(Pallets, 150, 0, 1, new Warehouse[0]).Status);
        }

        [Test]
        public void TiesUseReturnThenOrdinalIdWithoutSortingInput()
        {
            var routes = new[] { Depot("a", driveBack: 9), Depot("A"), Depot("Z", driveBack: 9) };
            for (int i = 0; i < 2; i++)
            {
                var trip = Choose(Pallets, 150, 1430, 1455, routes).Best.Value;
                Assert.AreEqual("Z", trip.WarehouseId);
                Assert.AreEqual(1454L, trip.ReturnAt);
                Assert.AreEqual("a", routes[0].Id);
                Assert.AreEqual("Z", routes[2].Id);
            }
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Choose(null, 0, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Best);
            var blocked = Choose(CargoFit.Feature.None, 150, 1430, 1455, new[] { Depot("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Best);
        }

        [Test]
        public void InvalidRowsInvalidateEvenAnEarlierWinner()
        {
            foreach (var bad in new[] {
                Depot(" "), Depot("A"), Depot("B", closes: 1440), Depot("B", issue: -1),
                Depot("B", size: 0), Depot("B", back: -1), Depot("B", travel: -1),
                Depot("B", outbound: long.MaxValue), Depot("B", travel: long.MaxValue),
                Depot("B", issue: long.MaxValue), Depot("B", driveBack: long.MaxValue),
                new Warehouse("B", null, 0, 1, 0, 0, 0, 0, 0)
            })
            {
                var result = Choose(Pallets, 150, 1430, 1455, new[] { Depot("A"), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Best);
            }
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 0, 1, new Warehouse[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 150, 2, 1, new Warehouse[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 150, 0, 1, null).Status);
        }
    }
}
