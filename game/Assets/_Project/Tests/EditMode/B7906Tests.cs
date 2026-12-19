using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueDetour;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic event IDs and simulation minutes.
    public class B7906Tests
    {
        const CargoFit.Feature Rack = CargoFit.Feature.Pallets;
        static Stop Repair => new Stop("R", 0, 100, 2);
        static Stop[] Plan(long close = 100) => new[]
        {
            new Stop("A", 0, 11, 0), new Stop("B", 20, 26, 3), new Stop("C", 0, close, 0)
        };

        static Leg[] Roads(long last = 2) => new[]
        {
            new Leg("A", "B", 5), new Leg("B", "C", 10),
            new Leg("A", "R", 4), new Leg("R", "B", 4),
            new Leg("B", "R", 2), new Leg("R", "C", last)
        };

        static void Expect((CargoFit.Verdict Cargo, Outcome Status, int? Gap, long? ReturnMinute) actual,
            Outcome status, int? gap = null, long? minute = null,
            CargoFit.Verdict cargo = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(cargo, actual.Cargo);
            Assert.AreEqual(status, actual.Status);
            Assert.AreEqual(gap, actual.Gap);
            Assert.AreEqual(minute, actual.ReturnMinute);
        }

        [Test]
        public void LaterGapReturnsEarlier()
        {
            Expect(Choose(Rack, 10, Plan(), Repair, Roads()), Outcome.Scheduled, 1, 29);
        }

        [Test]
        public void WaitingAbsorbsDetourAndEarlierGapWinsTie()
        {
            Expect(Choose(Rack, 10, Plan(), Repair, Roads(6)), Outcome.Scheduled, 0, 33);
        }

        [Test]
        public void ReverseConnectionCannotReplaceMissingLeg()
        {
            var roads = Roads();
            roads[3] = new Leg("B", "A", 4);
            roads[5] = new Leg("C", "R", 2);
            Expect(Choose(Rack, 10, Plan(), Repair, roads), Outcome.NoSolution);
        }

        [Test]
        public void ZeroServiceCannotStartAtClosingTime()
        {
            Expect(Choose(Rack, 10, Plan(29), Repair, Roads()), Outcome.NoSolution);
        }

        [Test]
        public void WaitAtRepairAndFinishAtBothClosingTimes()
        {
            var plan = Plan();
            plan[2] = new Stop("C", 0, 38, 4);
            Expect(Choose(Rack, 10, plan, new Stop("R", 30, 32, 2), Roads()), Outcome.Scheduled, 1, 38);
            plan[2] = new Stop("C", 0, 37, 4);
            Expect(Choose(Rack, 10, plan, new Stop("R", 30, 32, 2), Roads()), Outcome.NoSolution);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            Expect(Choose(null, -1, null, default, null), Outcome.CargoBlocked, cargo: CargoFit.Verdict.Unknown);
            Expect(Choose((CargoFit.Feature)8, 10, Plan(), Repair, Roads()), Outcome.CargoBlocked,
                cargo: CargoFit.Verdict.Unknown);
            Expect(Choose(CargoFit.Feature.None, 10, Plan(), Repair, Roads()), Outcome.CargoBlocked,
                cargo: CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidPlanOrRepair()
        {
            Expect(Choose(Rack, -1, Plan(), Repair, Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, null, Repair, Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, new[] { Plan()[0] }, Repair, Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, Plan(), new Stop(" ", 0, 1, 0), Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, Plan(), new Stop("A", 0, 1, 0), Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, Plan(), new Stop("R", 2, 2, 0), Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, Plan(), new Stop("R", 0, 2, -1), Roads()), Outcome.InvalidData);
            Expect(Choose(Rack, 10, new[] { Plan()[0], Plan()[0] }, Repair, Roads()), Outcome.InvalidData);
        }

        [Test]
        public void InvalidMatrix()
        {
            Expect(Choose(Rack, 10, Plan(), Repair, null), Outcome.InvalidData);
            Expect(Choose(Rack, 10, Plan(), Repair, Roads(-1)), Outcome.InvalidData);
            var roads = Roads();
            roads[5] = roads[0];
            Expect(Choose(Rack, 10, Plan(), Repair, roads), Outcome.InvalidData);
            roads[5] = new Leg("R", "c", 2);
            Expect(Choose(Rack, 10, Plan(), Repair, roads), Outcome.InvalidData);
        }

        [Test]
        public void OverflowIsInvalidEvenWithAnotherCandidate()
        {
            Expect(Choose(Rack, 10, Plan(), Repair, Roads(long.MaxValue)), Outcome.InvalidData);
            Expect(Choose(Rack, 10, Plan(), new Stop("R", 0, long.MaxValue, long.MaxValue), Roads()),
                Outcome.InvalidData);
        }

        [Test]
        public void RepeatableWithoutReorderingInputs()
        {
            var plan = Plan();
            var roads = Roads();
            var first = Choose(Rack, 10, plan, Repair, roads);
            Assert.AreEqual(first, Choose(Rack, 10, plan, Repair, roads));
            Assert.AreEqual(Plan(), plan);
            Assert.AreEqual(Roads(), roads);
            System.Array.Reverse(roads);
            Assert.AreEqual(first, Choose(Rack, 10, plan, Repair, roads));
        }
    }
}
