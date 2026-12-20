using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DartsSpareBoards;

namespace Game.Tests.EditMode
{
    public class B11112Tests
    {
        // WORKING_VALUE: fictional tournament, continuous minutes across midnight.
        static Warehouse Depot(string id) => new Warehouse
        {
            Id = id, AvailableSeries = new[] { "S", "T" },
            OutboundMm = 3000000, InboundMm = 2000000,
            OutboundMinutes = 7, InboundMinutes = 8,
            OpensAt = 1440, ClosesAt = 1450, IssueMinutes = 5
        };

        static void Expect(Outcome status, params Warehouse[] options)
        {
            var answer = Choose(CargoFit.Feature.Pallets, "S", 1430, 1453, options);
            Assert.AreEqual(status, answer.Status);
            Assert.AreEqual(false, answer.Result.HasValue);
        }

        [Test]
        public void ShortestRoundTripCanReturnExactlyAtDeadline()
        {
            var early = Depot("A");
            early.OpensAt = 1430;
            early.OutboundMm = 1000000;
            early.InboundMm = 5000000;
            var winner = Depot("B");
            winner.ClosesAt = 1445;
            var answer = Choose(CargoFit.Feature.Pallets, "S", 1430, 1453, new[] { early, winner });
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Fit);
            Assert.AreEqual(Outcome.Found, answer.Status);
            var trip = answer.Result.Value;
            Assert.AreEqual("B", trip.WarehouseId);
            Assert.AreEqual(5000000L, trip.DistanceMm);
            Assert.AreEqual(1437L, trip.Arrival);
            Assert.AreEqual(1440L, trip.IssueStart);
            Assert.AreEqual(1445L, trip.IssueEnd);
            Assert.AreEqual(1453L, trip.ReturnAt);
        }

        [Test]
        public void OpeningOneMinuteTooLate()
        {
            var late = Depot("A");
            late.OpensAt++;
            late.OutboundMm--;
            Expect(Outcome.TooLate, late);
            var choice = Choose(CargoFit.Feature.Pallets, "S", 1430, 1453, new[] { late, Depot("B") });
            Assert.AreEqual("B", choice.Result.Value.WarehouseId);
        }

        [Test]
        public void WholeIssueMustFit()
        {
            var w = Depot("A");
            w.ClosesAt = 1444;
            Expect(Outcome.TooLate, w);
            w.OutboundMinutes = 14;
            Expect(Outcome.TooLate, w);
        }

        [Test]
        public void NoMatchingSeries()
        {
            var w = Depot("A");
            w.AvailableSeries = new[] { "s" };
            Expect(Outcome.NoStock, w);
            Expect(Outcome.NoStock);
        }

        [Test]
        public void RepeatableReturnThenOrdinalTieBreak()
        {
            var later = Depot("A");
            var first = Depot("Z");
            var second = Depot("a");
            first.InboundMinutes = second.InboundMinutes = 7;
            var options = new[] { second, later, first };
            for (int i = 0; i < 2; i++)
            {
                var trip = Choose(CargoFit.Feature.Pallets, "S", 1430, 1453, options).Result.Value;
                Assert.AreEqual("Z", trip.WarehouseId);
                Assert.AreEqual(1452L, trip.ReturnAt);
                Assert.AreEqual("a", options[0].Id);
                Assert.AreEqual("S", options[0].AvailableSeries[0]);
            }
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Choose(null, null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(false, unknown.Result.HasValue);
            var blocked = Choose(CargoFit.Feature.None, "S", 1430, 1453, new[] { Depot("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.Blocked, blocked.Status);
            Assert.AreEqual(false, blocked.Result.HasValue);
        }

        [Test]
        public void RejectInvalidOptionsEvenAfterWinner()
        {
            Expect(Outcome.InvalidData, Depot("A"), Depot("A"));
            Expect(Outcome.InvalidData, Depot(" "));
            var w = Depot("B");
            w.InboundMinutes = -1;
            Expect(Outcome.InvalidData, Depot("A"), w);
            w = Depot("B");
            w.ClosesAt = w.OpensAt;
            Expect(Outcome.InvalidData, w);
            w = Depot("B");
            w.AvailableSeries = new[] { "S", "S" };
            Expect(Outcome.InvalidData, w);
            Assert.AreEqual(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, "S", 2, 1, new[] { Depot("A") }).Status);
        }

        [Test]
        public void RejectOverflow()
        {
            var w = Depot("A");
            w.InboundMm = long.MaxValue;
            Expect(Outcome.InvalidData, w);
            w = Depot("A");
            w.InboundMinutes = long.MaxValue;
            Expect(Outcome.InvalidData, w);
        }
    }
}
