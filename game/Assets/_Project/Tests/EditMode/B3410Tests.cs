using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritSiloRoom;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes and kg.
    public class B3410Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly Movement[] Empty = new Movement[0];

        [Test]
        public void IssuesFirstThroughEtaWithoutMutatingInput()
        {
            var moves = new[] {
                new Movement("A", 20, Kind.Delivery, 40),
                new Movement("late", 21, Kind.Issue, 100),
                new Movement("Z", 20, Kind.Issue, 50),
                new Movement("past", 10, Kind.Delivery, 100)
            };
            var r = Forecast(Bulk, 100, 80, 50, 10, 20, moves, (20, 25, 5));
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Planned, r.Status);
            Assert.AreEqual(70L, r.StockKg);
            Assert.AreEqual(30L, r.AcceptedKg);
            Assert.AreEqual(20L, r.RemainingKg);
            Assert.AreEqual("A", moves[0].Id);
        }

        [Test]
        public void LaterIssueCannotRepairEarlierOverflow()
        {
            var r = Forecast(Bulk, 100, 90, 50, 10, 20, new[] {
                new Movement("later", 15, Kind.Issue, 40),
                new Movement("a", 12, Kind.Delivery, 10),
                new Movement("Z", 12, Kind.Delivery, 5)
            });
            Assert.AreEqual(Outcome.OverCapacity, r.Status);
            Assert.AreEqual("a", r.FailedMovement.Value.Id);
            Assert.AreEqual(12L, r.FailedMovement.Value.Minute);
            Assert.AreEqual(95L, r.StockKg);
            Assert.AreEqual(0L, r.AcceptedKg);
        }

        [Test]
        public void SameMinuteDeliveryCannotCoverShortage()
        {
            var r = Forecast(Bulk, 100, 1, 50, 10, 20, new[] {
                new Movement("A", 11, Kind.Delivery, 2),
                new Movement("B", 11, Kind.Issue, 2)
            });
            Assert.AreEqual(Outcome.Shortage, r.Status);
            Assert.AreEqual("B", r.FailedMovement.Value.Id);
        }

        [Test]
        public void MissingOrUnsuitableEquipmentSkipsPlanning()
        {
            var unknown = Forecast(null, 100, 10, 5, 0, 1, Empty);
            var wrong = Forecast(CargoFit.Feature.Pallets, 100, 10, 5, 0, 1, Empty);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotPlanned, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrong.Fit);
            Assert.AreEqual(Outcome.NotPlanned, wrong.Status);
        }

        [Test]
        public void InvalidDataIsDistinctFromImpossibleSchedule()
        {
            var m = new Movement("A", 1, Kind.Issue, 5);
            Assert.AreEqual(Outcome.InvalidInput, Forecast(Bulk, 10, 0, 1, 0, 1, new[] { m, m }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Forecast(Bulk, 10, 0, 1, 0, 1,
                new[] { new Movement(" ", 1, Kind.Issue, 5) }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Forecast(Bulk, 10, 0, 1, 0, 1,
                new[] { new Movement("A", 1, Kind.Delivery, -1) }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Forecast(Bulk, 10, 11, 1, 0, 1, Empty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Forecast(Bulk, 10, 0, -1, 0, 1, Empty).Status);
            Assert.AreEqual(Outcome.InvalidInput, Forecast(Bulk, 10, 0, 1, 2, 1, Empty).Status);
        }

        [Test]
        public void BoundsDoNotWrap()
        {
            const long max = long.MaxValue;
            Assert.AreEqual(Outcome.OverCapacity, Forecast(Bulk, max, max, 1, 0, max,
                new[] { new Movement("A", max, Kind.Delivery, 1) }).Status);
            Assert.AreEqual(Outcome.OutsideWindow, Forecast(Bulk, 10, 0, 1, 0, max - 1, Empty, (0, max, 2)).Status);
            Assert.AreEqual(Outcome.OutsideWindow, Forecast(Bulk, 10, 0, 1, 0, max, Empty, (0, max, 0)).Status);
            Assert.AreEqual(max, Forecast(Bulk, max, 0, max, 0, 0, Empty).AcceptedKg);
            Assert.AreEqual(max, Forecast(Bulk, max, max, max, 0, 0, Empty).RemainingKg);
        }
    }
}
