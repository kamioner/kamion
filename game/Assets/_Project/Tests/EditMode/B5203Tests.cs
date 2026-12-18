using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessClocks;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stations, clocks, modes and simulation minutes.
    public class B5203Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PicksTightestFitAcrossMidnightAndBreaksTiesOrdinally()
        {
            var stations = new[] { new Station("z", "r", 1430), new Station("a", "r", 1440) };
            var clocks = new[] { new Clock("0", 40, "r"), new Clock("a", 30, "r"),
                new Clock("Z", 30, "b", "r"), new Clock("1", 29, "r") };
            var first = Allocate(Pallets | CargoFit.Feature.Refrigeration, 1460, stations, clocks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(true, first.Result.Feasible);
            var rows = first.Result.Assignments;
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("z", rows[0].StationId);
            Assert.AreEqual("Z", rows[0].ClockId);
            Assert.AreEqual(0L, rows[0].SpareMinutes);
            Assert.AreEqual("a", rows[1].StationId);
            Assert.AreEqual("1", rows[1].ClockId);
            Assert.AreEqual(9L, rows[1].SpareMinutes);
        }

        [Test]
        public void KeepsStationPriorityAndNeverReusesAClock()
        {
            var plan = Allocate(Pallets, 10, new[] { new Station("z", "r", 0), new Station("a", "b", 0) },
                new[] { new Clock("x", 10, "r", "b"), new Clock("y", 11, "r") }).Result;
            Assert.AreEqual(false, plan.Feasible);
            Assert.AreEqual("x", plan.Assignments[0].ClockId);
            Assert.AreEqual("a", plan.Assignments[1].StationId);
            Assert.AreEqual(null, plan.Assignments[1].ClockId);
            Assert.AreEqual(null, plan.Assignments[1].SpareMinutes);
        }

        [Test]
        public void UnsupportedModeAndOneMinuteShortLeaveClockForLater()
        {
            var plan = Allocate(Pallets, 10, new[] { new Station("1", "R", 1),
                new Station("2", "r", 0), new Station("3", "r", 1) },
                new[] { new Clock("x", 9, "r") }).Result;
            Assert.AreEqual(false, plan.Feasible);
            Assert.AreEqual(null, plan.Assignments[0].ClockId);
            Assert.AreEqual(null, plan.Assignments[1].ClockId);
            Assert.AreEqual("x", plan.Assignments[2].ClockId);
        }

        [Test]
        public void HandlesMaximumMinuteWithoutAddingRuntimeToStart()
        {
            var plan = Allocate(Pallets, long.MaxValue, new[] { new Station("s", "r", long.MaxValue - 1) },
                new[] { new Clock("x", long.MaxValue, "r") }).Result;
            Assert.AreEqual(long.MaxValue - 1, plan.Assignments[0].SpareMinutes);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Allocate(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.Result);
            var blocked = Allocate(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.AreEqual(null, blocked.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenWhenNoMatchExists()
        {
            var s = new Station("s", "r", 0);
            var c = new Clock("c", 1, "b");
            var stations = new[] { s };
            var clocks = new[] { c };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, 1, null, clocks));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, 1, stations, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, new[] { s, s }, clocks));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, stations, new[] { c, c }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, new[] { new Station(" ", "r", 0) }, clocks));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, new[] { new Station("s", null, 0) }, clocks));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, stations, new[] { new Clock(null, 1, "r") }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, stations, new[] { new Clock("c", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, stations, new[] { new Clock("c", 1, " ") }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, stations, new[] { new Clock("c", 1, "r", "r") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 0, stations, clocks));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 1, stations, new[] { new Clock("c", -1, "r") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 1, new[] { new Station("s", "r", 1) }, clocks));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, long.MaxValue,
                new[] { new Station("s", "r", long.MinValue) }, clocks));
        }

        [Test]
        public void RepeatedCallsPreserveInputs()
        {
            var stations = new[] { new Station("z", "r", 0), new Station("a", "r", 0) };
            var modes = new[] { "r", "b" };
            var clocks = new[] { new Clock("z", 2, modes), new Clock("a", 2, modes) };
            var first = Allocate(Pallets, 1, stations, clocks).Result;
            var second = Allocate(Pallets, 1, stations, clocks).Result;
            Assert.AreEqual("a", first.Assignments[0].ClockId);
            Assert.AreEqual("z", first.Assignments[1].ClockId);
            Assert.AreEqual(first.Assignments[0], second.Assignments[0]);
            Assert.AreEqual(first.Assignments[1], second.Assignments[1]);
            Assert.AreEqual("z", stations[0].Id);
            Assert.AreEqual("z", clocks[0].Id);
            Assert.AreEqual("r", modes[0]);
        }
    }
}
