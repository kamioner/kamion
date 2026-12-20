using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DetourConvoy;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample times are continuous simulation minutes.
    public class B7008Tests
    {
        [Test]
        public void UnsortedWindowsAllowFinishAtBoundaryAcrossMidnight()
        {
            var windows = new[] { new Window("later", 1500, 1550), new Window("first", 1438, 1448) };
            var result = Plan(Feature.Pallets | Feature.Refrigeration, 1430, 1435, 10, windows);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.AreEqual("first", result.Trip.WindowId);
            Assert.AreEqual(1438L, result.Trip.DepartureMinute);
            Assert.AreEqual(1448L, result.Trip.FinishMinute);
            Assert.AreEqual(8L, result.Trip.TruckWaitMinutes);
            Assert.AreEqual(3L, result.Trip.PilotWaitMinutes);
            Assert.AreEqual("later", windows[0].Id);
            Assert.AreEqual(1438L, windows[1].FromMinute);
        }

        [Test]
        public void LatePilotForcesNextWindow()
        {
            var windows = new[] { new Window("a", 0, 20), new Window("b", 30, 45) };
            var trip = Plan(Feature.Pallets, 5, 11, 10, windows).Trip;
            Assert.AreEqual("b", trip.WindowId);
            Assert.AreEqual(30L, trip.DepartureMinute);
            Assert.AreEqual(25L, trip.TruckWaitMinutes);
            Assert.AreEqual(19L, trip.PilotWaitMinutes);
        }

        [Test]
        public void OrdinalTieIsRepeatableWhenTruckArrivesLast()
        {
            var windows = new[] { new Window("a", 0, 20), new Window("Z", 5, 25) };
            var trip = Plan(Feature.Pallets, 10, 4, 5, windows).Trip;
            var again = Plan(Feature.Pallets, 10, 4, 5, windows).Trip;
            Assert.AreEqual("Z", trip.WindowId);
            Assert.AreEqual(0L, trip.TruckWaitMinutes);
            Assert.AreEqual(6L, trip.PilotWaitMinutes);
            Assert.AreEqual(trip.WindowId, again.WindowId);
            Assert.AreEqual(trip.DepartureMinute, again.DepartureMinute);
            Assert.AreEqual(trip.FinishMinute, again.FinishMinute);
            Assert.AreEqual(trip.TruckWaitMinutes, again.TruckWaitMinutes);
            Assert.AreEqual(trip.PilotWaitMinutes, again.PilotWaitMinutes);
        }

        [Test]
        public void CannotCombineAdjacentWindowsOrLeaveAtClosing()
        {
            var windows = new[] { new Window("a", 0, 5), new Window("b", 5, 10) };
            var result = Plan(Feature.Pallets, 0, 0, 6, windows);
            Assert.AreEqual(Status.NoWindow, result.State);
            Assert.AreEqual(null, result.Trip);
            Assert.AreEqual(Status.NoWindow, Plan(Feature.Pallets, 0, 10, 1, windows).State);
            Assert.AreEqual(Status.NoWindow, Plan(Feature.Pallets, 0, 0, 1, new Window[0]).State);
        }

        [Test]
        public void RemainingTimeCannotWrap()
        {
            const long end = long.MaxValue;
            var windows = new[] { new Window("a", end - 1, end) };
            var trip = Plan(Feature.Pallets, 0, 0, 1, windows).Trip;
            Assert.AreEqual(end, trip.FinishMinute);
            Assert.AreEqual(end - 1, trip.TruckWaitMinutes);
            Assert.AreEqual(Status.NoWindow, Plan(Feature.Pallets, 0, 0, end, windows).State);
        }

        [Test]
        public void RejectsInvalidTimesAndMissingList()
        {
            var windows = new[] { new Window("a", 0, 10) };
            Assert.AreEqual(Status.InvalidInput, Plan(Feature.Pallets, -1, 0, 1, windows).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Feature.Pallets, 0, -1, 1, windows).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Feature.Pallets, 0, 0, 0, windows).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Feature.Pallets, 0, 0, -1, windows).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Feature.Pallets, 0, 0, 1, null).State);
        }

        [Test]
        public void InvalidDefinitionAfterValidCandidateVoidsPlan()
        {
            foreach (var bad in new[] { new Window(null, 0, 1), new Window(" ", 0, 1),
                new Window("a", 20, 30), new Window("b", -1, 5),
                new Window("b", 5, 5), new Window("b", 6, 5) })
            {
                var result = Plan(Feature.Pallets, 0, 0, 1, new[] { new Window("a", 0, 10), bad });
                Assert.AreEqual(Status.InvalidInput, result.State);
                Assert.AreEqual(null, result.Trip);
            }
        }

        [Test]
        public void CargoVerdictPrecedesScheduling()
        {
            foreach (var declared in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = Plan(declared, 0, 0, 1, new[] { new Window("a", 0, 10) });
                Assert.AreEqual(declared == null || declared == (Feature)8
                    ? Verdict.Unknown : Verdict.Incompatible, result.Fit);
                Assert.AreEqual(Status.CargoRejected, result.State);
                Assert.AreEqual(null, result.Trip);
            }
        }
    }
}
