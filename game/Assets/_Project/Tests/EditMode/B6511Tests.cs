using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CinemaRain;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times, seats, IDs and screen formats are synthetic.
    public class B6511Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static readonly Hall Exact = new Hall("B", 80, "wide", 8, 12);

        [Test]
        public void ShortestEligibleDriveWinsEvenWithLaterSetupFinish()
        {
            var halls = new[] {
                new Hall("small", 79, "wide", 1, 0),
                new Hall("screen", 80, "Wide", 2, 0),
                new Hall("late", 80, "wide", 3, 18),
                new Hall("fastSetup", 90, "wide", 9, 0),
                Exact
            };
            var result = Select(Load | CargoFit.Feature.Refrigeration, 1435, 1455, 80, "wide", halls);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            var plan = result.Selection.Value;
            Assert.AreEqual("B", plan.Destination.Id);
            Assert.AreEqual(1443L, plan.ArrivalMinute);
            Assert.AreEqual(1455L, plan.ReadyMinute);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReordering()
        {
            var other = new Hall("a", 80, "wide", 8, 0);
            var halls = new[] { other, Exact };
            var first = Select(Load, 0, 20, 80, "wide", halls);
            Assert.AreEqual("B", first.Selection.Value.Destination.Id);
            Assert.AreEqual(first, Select(Load, 0, 20, 80, "wide", halls));
            Assert.AreEqual(first, Select(Load, 0, 20, 80, "wide", new[] { Exact, other }));
            Assert.AreEqual(other, halls[0]);
            Assert.AreEqual(Exact, halls[1]);
        }

        [Test]
        public void NoFeasibleHallHasNoPlan()
        {
            CheckNone(Outcome.NoHall, new Hall[0]);
            CheckNone(Outcome.NoHall, new[] { Exact }, show: 19);
            CheckNone(Outcome.NoHall, new[] { Exact }, seats: 81);
            CheckNone(Outcome.NoHall, new[] { Exact }, format: "flat");
            CheckNone(Outcome.NoHall, new[] { Exact }, closure: 21);
        }

        [Test]
        public void InvalidRequest()
        {
            CheckNone(Outcome.InvalidData, null);
            CheckNone(Outcome.InvalidData, new[] { Exact }, closure: -1);
            CheckNone(Outcome.InvalidData, new[] { Exact }, show: -1);
            CheckNone(Outcome.InvalidData, new[] { Exact }, seats: 0);
            CheckNone(Outcome.InvalidData, new[] { Exact }, format: " ");
        }

        [Test]
        public void InvalidHallAfterWinnerInvalidatesWholeRequest()
        {
            foreach (var bad in new[] {
                default(Hall), new Hall(" ", 80, "wide", 0, 0),
                new Hall("B ", 80, "wide", 0, 0), Exact,
                new Hall("B", 1, "flat", 1, 1),
                new Hall("C", 0, "wide", 1, 1), new Hall("C", 80, null, 1, 1),
                new Hall("C", 80, "wide", -1, 1), new Hall("C", 80, "wide", 1, -1)
            })
                CheckNone(Outcome.InvalidData, new[] { Exact, bad });
        }

        [Test]
        public void BothAdditionsGuardedAtMaximumMinute()
        {
            long max = long.MaxValue;
            CheckNone(Outcome.InvalidData, new[] { Exact }, max - 7, max);
            CheckNone(Outcome.InvalidData, new[] { Exact }, max - 19, max);
            Assert.AreEqual(max, Select(Load, max - 20, max, 80, "wide", new[] { Exact }).Selection.Value.ReadyMinute);
            var here = new Hall("here", 80, "wide", 0, 0);
            Assert.AreEqual(max, Select(Load, max, max, 80, "wide", new[] { here }).Selection.Value.ReadyMinute);
        }

        [Test]
        public void CargoGatePrecedesSelection()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Select(declared, 0, 20, 80, "wide", new[] { Exact });
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, result.Status);
            Assert.IsFalse(result.Selection.HasValue);
        }

        private static void CheckNone(Outcome expected, Hall[] halls, long closure = 0,
            long show = 20, int seats = 80, string format = "wide")
        {
            var result = Select(Load, closure, show, seats, format, halls);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Selection.HasValue);
        }
    }
}
