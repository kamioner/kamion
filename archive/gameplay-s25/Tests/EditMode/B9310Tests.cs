using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaHeatDrop;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional route, continuous simulation minutes.
    public class B9310Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RouteAccumulatesAcrossMidnight()
        {
            var stops = new[] { new Stop("Z", 8, 4), new Stop("A", 10, 5) };
            var packs = new[] { new Package("a", "A", 1470, 7), new Package("z", "Z", 1450, 3) };
            var result = Evaluate(Pallets, 1430, stops, packs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.OnTime, result.Status);
            Assert.IsNull(result.FirstLate);
            Assert.AreEqual(2, result.Deliveries.Count);
            var first = result.Deliveries[0];
            var second = result.Deliveries[1];
            Assert.AreEqual(("z", "Z", 1442L, 1447L, 5L),
                (first.PackageId, first.StopId, first.UnloadEndMinute, first.DeadlineMinute, first.SlackMinutes));
            Assert.AreEqual(("a", "A", 1457L, 1463L, 6L),
                (second.PackageId, second.StopId, second.UnloadEndMinute, second.DeadlineMinute, second.SlackMinutes));
        }

        [Test]
        public void SharedUnloadHasTwoDeadlines()
        {
            var result = Evaluate(Pallets, 100, new[] { new Stop("P", 15, 5) },
                new[] { new Package("A", "P", 130, 10), new Package("B", "P", 125, 6) });
            Assert.AreEqual(Outcome.Late, result.Status);
            Assert.AreEqual(120L, result.Deliveries[0].UnloadEndMinute);
            Assert.AreEqual(120L, result.Deliveries[1].UnloadEndMinute);
            Assert.AreEqual(0L, result.Deliveries[0].SlackMinutes);
            Assert.AreEqual(-1L, result.Deliveries[1].SlackMinutes);
            Assert.AreEqual("B", result.FirstLate.Value.PackageId);
        }

        [Test]
        public void EventOrderThenOrdinalIsRepeatable()
        {
            var stops = new[] { new Stop("Z", 0, 0), new Stop("A", 0, 0) };
            var packs = new[] { new Package("a", "Z", 0, 2), new Package("A", "A", 0, 3),
                new Package("Z", "Z", 0, 1) };
            var first = Evaluate(Pallets, 0, stops, packs);
            var again = Evaluate(Pallets, 0, stops, packs);
            Assert.AreEqual("Z", first.FirstLate.Value.PackageId);
            Assert.AreEqual("a", first.Deliveries[1].PackageId);
            Assert.AreEqual("A", first.Deliveries[2].PackageId);
            Assert.AreEqual(first.FirstLate, again.FirstLate);
            Assert.AreEqual(first.Deliveries, again.Deliveries);
            Assert.AreEqual("a", packs[0].Id);
            Assert.AreEqual("Z", stops[0].Id);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Evaluate(null, -1, null, null);
            var missing = Evaluate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, missing.Status);
            Assert.IsNull(unknown.Deliveries);
            Assert.IsNull(missing.Deliveries);
            Assert.IsNull(unknown.FirstLate);
            Assert.IsNull(missing.FirstLate);
        }

        static void Invalid(long start, Stop[] stops, Package[] packs)
        {
            var result = Evaluate(Pallets, start, stops, packs);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Deliveries);
            Assert.IsNull(result.FirstLate);
        }

        [Test]
        public void RejectsMalformedManifest()
        {
            var stops = new[] { new Stop("P", 1, 2) };
            var packs = new[] { new Package("X", "P", 10, 2) };
            Invalid(-1, stops, packs);
            Invalid(0, null, packs);
            Invalid(0, stops, null);
            Invalid(0, new Stop[0], packs);
            Invalid(0, stops, new Package[0]);
            Invalid(0, new[] { stops[0], stops[0] }, packs);
            Invalid(0, new[] { new Stop(" ", 0, 0) }, packs);
            Invalid(0, new[] { new Stop("P", -1, 0) }, packs);
            Invalid(0, new[] { new Stop("P", 0, -1) }, packs);
            Invalid(0, stops, new[] { packs[0], packs[0] });
            Invalid(0, stops, new[] { new Package(null, "P", 1, 1) });
            Invalid(0, stops, new[] { new Package("X", "p", 1, 1) });
            Invalid(0, stops, new[] { new Package("X", null, 1, 1) });
            Invalid(0, stops, new[] { new Package("X", "P", -1, 1) });
            Invalid(0, stops, new[] { new Package("X", "P", 1, -1) });
        }

        [Test]
        public void OverflowDiscardsPartialResults()
        {
            var stops = new[] { new Stop("P", 1, 1), new Stop("Q", 1, 1) };
            Invalid(long.MaxValue - 3, stops, new[] { new Package("X", "P", 1, 0) });
            Invalid(0, stops, new[] { new Package("X", "P", 0, long.MaxValue) });
        }
    }
}
