using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingSpareBattery;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional capacities, distances and simulation minutes.
    public class B10712Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Depot(string id, long capacity = 2000, long opens = 110,
            long closes = 115, long issue = 5, long outbound = 6, long back = 10,
            long outMm = 700000, long backMm = 900000) =>
            new Warehouse(id, capacity, opens, closes, issue, outbound, back, outMm, backMm);

        [Test]
        public void ShorterTripWinsDespiteWaitingAndReturnsExactlyOnTime()
        {
            var r = Choose(Pallets, 2000, 100, 125, new[] {
                Depot("fast", opens: 100, outMm: 100000, backMm: 1800000),
                Depot("short"), Depot("late", back: 11, backMm: 1),
                Depot("empty", capacity: 0, outMm: 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.OnTime, r.Status);
            var trip = r.Best.Value;
            Assert.AreEqual("short", trip.Id);
            Assert.AreEqual(1600000L, trip.DistanceMm);
            Assert.AreEqual(106L, trip.Arrival);
            Assert.AreEqual(110L, trip.IssueStart);
            Assert.AreEqual(115L, trip.IssueEnd);
            Assert.AreEqual(125L, trip.ReturnAt);
        }

        [Test]
        public void StockedDepotOpensOneMinuteTooLate()
        {
            var r = Choose(Pallets, 2000, 100, 125, new[] { Depot("A", opens: 111, closes: 130) });
            Assert.AreEqual(Outcome.TooLate, r.Status);
            Assert.IsNull(r.Best);
        }

        [Test]
        public void ServiceMustFitOpeningHours()
        {
            Assert.AreEqual(Outcome.TooLate, Choose(Pallets, 2000, 100, 200,
                new[] { Depot("A", issue: 6), Depot("B", outbound: 15, issue: 0) }).Status);
        }

        [Test]
        public void InsufficientCapacityOrEmptyList()
        {
            var r = Choose(Pallets, 2000, 100, 125, new[] { Depot("A", 1999) });
            Assert.AreEqual(Outcome.NoStock, r.Status);
            Assert.IsNull(r.Best);
            Assert.AreEqual(Outcome.NoStock, Choose(Pallets, 2000, 100, 125, new Warehouse[0]).Status);
        }

        [Test]
        public void TieUsesTimeThenOrdinalIdWithoutReordering()
        {
            var input = new[] { Depot("A"), Depot("a", back: 9), Depot("Z", back: 9) };
            Assert.AreEqual("Z", Choose(Pallets, 2000, 100, 125, input).Best.Value.Id);
            Assert.AreEqual("Z", Choose(Pallets, 2000, 100, 125, input).Best.Value.Id);
            Assert.AreEqual("A", input[0].Id);
            Assert.AreEqual("a", input[1].Id);
            Assert.AreEqual("Z", input[2].Id);
            Assert.AreEqual("Z", Choose(Pallets, 2000, 100, 125,
                new[] { input[2], input[1], input[0] }).Best.Value.Id);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Choose(null, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Best);
            var blocked = Choose(CargoFit.Feature.None, 2000, 100, 125, new[] { Depot("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Best);
        }

        [Test]
        public void InvalidInputCancelsEarlierChoice()
        {
            foreach (var bad in new[] { Depot("A"), Depot(" "), Depot("B", -1),
                Depot("B", closes: 110), Depot("B", back: -1), Depot("B", outMm: -1),
                Depot("B", issue: -1), Depot("B", outMm: long.MaxValue),
                Depot("B", outbound: long.MaxValue), Depot("B", issue: long.MaxValue),
                Depot("B", back: long.MaxValue) })
            {
                var r = Choose(Pallets, 2000, 100, 125, new[] { Depot("A"), bad });
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.IsNull(r.Best);
            }
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 1, 0, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 0, 0, new Warehouse[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 1, 2, 1, new Warehouse[0]).Status);
        }
    }
}
