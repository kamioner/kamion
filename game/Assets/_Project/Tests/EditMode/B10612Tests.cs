using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SquashSpareStrings;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament, continuous simulation minutes.
    public class B10612Tests
    {
        private static Warehouse Depot(string id, long back = 3000000, long opens = 110,
            long closes = 115, int count = 2, decimal gauge = 1.2m, long minutes = 5) =>
            new Warehouse(id, gauge, count, 2000000, back, 7, minutes, opens, closes, 5);

        private static (CargoFit.Verdict Fit, Outcome? Status, Trip? Route) Run(params Warehouse[] list) =>
            Choose(CargoFit.Feature.Pallets, 1.2m, 2, 100, 120, list);

        [Test]
        public void ShortestTimelyRoundTripIncludesWaiting()
        {
            var result = Run(Depot("long", 4000000, 100), Depot("late", 1, 111, 130), Depot("ok"));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            var trip = result.Route.Value;
            Assert.AreEqual("ok", trip.Id);
            Assert.AreEqual(5000000L, trip.DistanceMm);
            Assert.AreEqual(107L, trip.Arrival);
            Assert.AreEqual(110L, trip.IssueStart);
            Assert.AreEqual(115L, trip.IssueEnd);
            Assert.AreEqual(120L, trip.ReturnMinute);
        }

        [Test]
        public void OpensOneMinuteTooLate()
        {
            var result = Run(Depot("A", opens: 111, closes: 130));
            Assert.AreEqual(Outcome.Late, result.Status);
            Assert.IsNull(result.Route);
        }

        [Test]
        public void IssueMustFitBeforeClosing()
        {
            Assert.AreEqual(Outcome.Late, Run(Depot("A", closes: 114)).Status);
            Assert.AreEqual(Outcome.Late, Run(Depot("B", opens: 90, closes: 107)).Status);
        }

        [Test]
        public void InsufficientOrWrongGauge()
        {
            var result = Run(Depot("A", count: 1), Depot("B", gauge: 1.21m));
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Route);
            Assert.AreEqual(Outcome.NoStock, Run().Status);
        }

        [Test]
        public void EarlierThenOrdinalAndRepeatable()
        {
            var data = new[] { Depot("a", minutes: 4), Depot("Z", minutes: 4), Depot("A") };
            var first = Run(data);
            Assert.AreEqual("Z", first.Route.Value.Id);
            Assert.AreEqual(119L, first.Route.Value.ReturnMinute);
            Assert.AreEqual(first, Run(data));
            Assert.AreEqual("a", data[0].Id);
            Assert.AreEqual(first, Run(data[2], data[1], data[0]));
        }

        [Test]
        public void RejectsInvalidInputEvenAfterValidCandidate()
        {
            Assert.AreEqual(Outcome.InvalidData, Run(Depot("A"), Depot("A")).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Depot(" ")).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Depot("B", count: -1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Depot("C", closes: 110)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 1m, 0, 1, 2, new Warehouse[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(null).Status);
        }

        [Test]
        public void OverflowDiscardsPartialResult()
        {
            var result = Run(Depot("A"), Depot("B", long.MaxValue));
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Route);
            Assert.AreEqual(Outcome.InvalidData, Run(Depot("C", minutes: long.MaxValue)).Status);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Choose(null, 0m, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Route);
            var denied = Choose(CargoFit.Feature.None, 1.2m, 2, 100, 120, new[] { Depot("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Fit);
            Assert.IsNull(denied.Status);
            Assert.IsNull(denied.Route);
        }
    }
}
