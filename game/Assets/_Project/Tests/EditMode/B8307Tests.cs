using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveDryPass;

namespace Game.Tests.EditMode
{
    // B-8307 — WORKING_VALUE, simulation minutes.
    public class B8307Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EmptyReturnMayCrossRainAndMidnight()
        {
            var trips = new[] { new Trip("Z", 3, 5), new Trip("A", 2, long.MaxValue) };
            var result = PlanTrips(Pallets, 1436, trips,
                new[] { new Window("a", 1430, 1439), new Window("b", 1442, 1446) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Plan.Starts.Count);
            Assert.AreEqual(("Z", 1436L), result.Plan.Starts[0]);
            Assert.AreEqual(("A", 1444L), result.Plan.Starts[1]);
            Assert.IsNull(result.Plan.FirstImpossibleId);
        }

        [Test]
        public void TouchingAndOverlappingWindowsAreContinuousAndRepeatable()
        {
            var windows = new[] { new Window("z", 6, 9), new Window("b", 1, 5),
                new Window("a", 1, 3), new Window("c", 4, 6) };
            var trips = new[] { new Trip("x", 6, 0), new Trip("X", 2, 0) };
            var first = PlanTrips(Pallets, 0, trips, windows).Plan;
            var again = PlanTrips(Pallets, 0, trips, windows).Plan;
            Assert.AreEqual(("x", 1L), first.Starts[0]);
            Assert.AreEqual(("X", 7L), first.Starts[1]);
            Assert.AreEqual(first.Starts, again.Starts);
            Assert.AreEqual("z", windows[0].Id);
            Assert.AreEqual("x", trips[0].Id);
        }

        [Test]
        public void RainDelaysWholeTripAndStopsAtFirstFailure()
        {
            var plan = PlanTrips(Pallets, 0, new[] { new Trip("a", 6, 0),
                new Trip("z", 4, 0), new Trip("b", 1, 0) },
                new[] { new Window("a", 0, 3), new Window("b", 4, 12),
                    new Window("c", 13, 15) }).Plan;
            Assert.AreEqual(1, plan.Starts.Count);
            Assert.AreEqual(("a", 4L), plan.Starts[0]);
            Assert.AreEqual("z", plan.FirstImpossibleId);
        }

        [Test]
        public void EmptyInputsAndEndBoundary()
        {
            var empty = PlanTrips(Pallets, 0, Array.Empty<Trip>(), Array.Empty<Window>()).Plan;
            Assert.IsNull(empty.FirstImpossibleId);
            Assert.AreEqual(0, empty.Starts.Count);
            var trips = new[] { new Trip("x", 1, 0) };
            Assert.AreEqual("x", PlanTrips(Pallets, 0, trips, Array.Empty<Window>()).Plan.FirstImpossibleId);
            Assert.AreEqual("x", PlanTrips(Pallets, 5, trips,
                new[] { new Window("w", 0, 5) }).Plan.FirstImpossibleId);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = PlanTrips(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var missing = PlanTrips(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void ValidateEvenAfterImpossibleTrip()
        {
            var trip = new Trip("t", 2, 0);
            var window = new Window("w", 0, 1);
            var trips = new[] { trip };
            var windows = new[] { window };
            Assert.Throws<ArgumentNullException>(() => PlanTrips(Pallets, 0, null, windows));
            Assert.Throws<ArgumentNullException>(() => PlanTrips(Pallets, 0, trips, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanTrips(Pallets, -1, trips, windows));
            foreach (var bad in new[] { trip, new Trip(" ", 1, 0), new Trip("a", 0, 0),
                new Trip("a", 1, -1), new Trip(null, 1, 0) })
                Assert.Throws<ArgumentException>(() => PlanTrips(Pallets, 0, new[] { trip, bad }, windows));
            foreach (var bad in new[] { window, new Window("", 0, 1), new Window("a", -1, 1),
                new Window("a", 1, 1), new Window("a", 2, 1) })
                Assert.Throws<ArgumentException>(() => PlanTrips(Pallets, 0, trips, new[] { window, bad }));
        }

        [Test]
        public void ReturnOverflowIsInvalidAndLoadedDurationCannotWrap()
        {
            var windows = new[] { new Window("w", 1, long.MaxValue) };
            var trip = new Trip("a", long.MaxValue - 1, 1);
            Assert.Throws<OverflowException>(() => PlanTrips(Pallets, 1,
                new[] { trip, new Trip("b", 1, 0) }, windows));
            Assert.AreEqual("a", PlanTrips(Pallets, 2, new[] { trip }, windows).Plan.FirstImpossibleId);
        }
    }
}
