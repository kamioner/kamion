using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackHoist;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario times are synthetic simulation minutes.
    public class B4608Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Scheduled(Result result, long start, long end)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(start, result.Plan?.Start);
            Assert.AreEqual(end, result.Plan?.End);
        }

        static void Rejected(Result result, Outcome status,
            CargoFit.Verdict verdict = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void CargoPrecedesScheduling()
        {
            Rejected(Find(null, -1, 0, null), Outcome.CargoBlocked, CargoFit.Verdict.Unknown);
            Rejected(Find((CargoFit.Feature)128, 0, 1, null), Outcome.CargoBlocked, CargoFit.Verdict.Unknown);
            Rejected(Find(CargoFit.Feature.None, 0, 1, null), Outcome.CargoBlocked, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void TouchingShiftsSpanMidnightAndBreakStartsAtFinish()
        {
            var windows = new[]
            {
                new Window("b", Kind.SiteBreak, 1450, 1460),
                new Window("c", Kind.Crew, 1440, 1470),
                new Window("H", Kind.Hoist, 1400, 1445),
                new Window("C", Kind.Crew, 1420, 1440),
                new Window("h", Kind.Hoist, 1445, 1470)
            };
            var original = (Window[])windows.Clone();
            Scheduled(Find(Pallets | CargoFit.Feature.Refrigeration, 1430, 20, windows), 1430, 1450);
            CollectionAssert.AreEqual(original, windows);
            System.Array.Reverse(windows);
            Scheduled(Find(Pallets, 1430, 20, windows), 1430, 1450);
        }

        [Test]
        public void OverlappingBreaksDelayUntilFirstFullGap()
        {
            var windows = new[]
            {
                new Window("c", Kind.Crew, 0, 60),
                new Window("h", Kind.Hoist, 5, 55),
                new Window("x", Kind.SiteBreak, 14, 20),
                new Window("y", Kind.SiteBreak, 18, 25),
                new Window("z", Kind.SiteBreak, 35, 40)
            };
            Scheduled(Find(Pallets, 0, 9, windows), 5, 14);
            Scheduled(Find(Pallets, 0, 10, windows), 25, 35);
            Scheduled(Find(Pallets, 25, 11, windows), 40, 51);
            Rejected(Find(Pallets, 0, 16, windows), Outcome.NoSlot);
        }

        [Test]
        public void NestedShiftsAndOneMinuteGap()
        {
            var windows = new[]
            {
                new Window("c", Kind.Crew, 0, 20),
                new Window("inner", Kind.Crew, 2, 5),
                new Window("h", Kind.Hoist, 0, 10),
                new Window("second", Kind.Hoist, 11, 20)
            };
            Scheduled(Find(Pallets, 0, 10, windows), 0, 10);
            Rejected(Find(Pallets, 1, 10, windows), Outcome.NoSlot);
            Rejected(Find(Pallets, 0, 1, new Window[0]), Outcome.NoSlot);
        }

        [Test]
        public void InvalidInputsNeverYieldPartialPlan()
        {
            var crew = new Window("c", Kind.Crew, 0, 10);
            var valid = new[] { crew, new Window("h", Kind.Hoist, 0, 10) };
            Rejected(Find(Pallets, 0, 1, null), Outcome.InvalidData);
            Rejected(Find(Pallets, -1, 1, valid), Outcome.InvalidData);
            Rejected(Find(Pallets, 0, 0, valid), Outcome.InvalidData);
            Rejected(Find(Pallets, 0, -1, valid), Outcome.InvalidData);
            foreach (var bad in new[]
            {
                crew, new Window(null, Kind.Crew, 0, 1), new Window(" ", Kind.Hoist, 0, 1),
                new Window("b", Kind.SiteBreak, -1, 1), new Window("b", Kind.SiteBreak, 1, 1),
                new Window("b", Kind.Crew, 2, 1), new Window("b", (Kind)99, 0, 1)
            })
                Rejected(Find(Pallets, 0, 1, new[] { crew, valid[1], bad }), Outcome.InvalidData);
        }

        [Test]
        public void LastRepresentableMinuteDoesNotWrap()
        {
            const long end = long.MaxValue;
            var windows = new[]
            {
                new Window("c", Kind.Crew, end - 1, end),
                new Window("h", Kind.Hoist, 0, end)
            };
            Scheduled(Find(Pallets, end - 1, 1, windows), end - 1, end);
            Rejected(Find(Pallets, end - 1, 2, windows), Outcome.InvalidData);
            Rejected(Find(Pallets, 0, 2, windows), Outcome.NoSlot);
        }
    }
}
