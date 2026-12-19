using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PaneRescueCrew;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic schedules in simulation minutes.
    public sealed class B7911Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Window[] Open = { new Window(0, 30) };
        static Installer On(string id, long from, long to) =>
            new Installer(id, new[] { new Window(from, to) });

        static void Check((CargoFit.Verdict Fit, Outcome? Status, Window? Meeting) result,
            Outcome? status, long? from = null, long? to = null,
            CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(from, result.Meeting?.From);
            Assert.AreEqual(to, result.Meeting?.To);
        }

        [Test]
        public void CargoTakesPriority()
        {
            Check(Find(null, -1, 0, 0, null, null), null, fit: CargoFit.Verdict.Unknown);
            Check(Find((CargoFit.Feature)99, 0, 1, 1, null, null), null, fit: CargoFit.Verdict.Unknown);
            Check(Find(CargoFit.Feature.None, -1, 0, 0, null, null), null, fit: CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void OverlapCountsOnce()
        {
            var a = new Installer("A", new[] { new Window(0, 20), new Window(5, 25) });
            Check(Find(Pallets, 0, 5, 2, Open, new[] { a }), Outcome.Unavailable);
            Check(Find(Pallets, 0, 25, 1, Open, new[] { a }), Outcome.Found, 0, 25);
        }

        [Test]
        public void HandoverAtTouchingOpeningsEndsAtClosing()
        {
            var yard = new[] { new Window(15, 30), new Window(0, 15) };
            var crew = new[] { On("a", 0, 30), On("A", 0, 15), On("B", 15, 31) };
            Check(Find(Pallets, 7, 23, 2, yard, crew), Outcome.Found, 7, 30);
            Check(Find(Pallets, 7, 24, 2, yard, crew), Outcome.Unavailable);
        }

        [Test]
        public void GapsResetAndEarliestWinsWithoutMutation()
        {
            var yard = new[] { new Window(9, 30), new Window(0, 8) };
            var shifts = new[] { new Window(12, 30), new Window(0, 11) };
            var crew = new[] { On("Z", 0, 30), new Installer("B", shifts) };
            for (int i = 0; i < 2; i++)
            {
                Check(Find(Pallets, 3, 5, 2, yard, crew), Outcome.Found, 3, 8);
                Check(Find(Pallets, 3, 6, 2, yard, crew), Outcome.Found, 12, 18);
            }
            Assert.AreEqual(9L, yard[0].From);
            Assert.AreEqual(12L, shifts[0].From);
            Assert.AreEqual("Z", crew[0].Id);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidSlot()
        {
            var a = On("A", 0, 30);
            foreach (var bad in new[] { a, On(null, 0, 1), On(" ", 0, 1), On(" A", 0, 1),
                On("B", -1, 1), On("B", 4, 4), On("B", 5, 4), new Installer("B", null) })
                Check(Find(Pallets, 0, 1, 1, Open, new[] { a, bad }), Outcome.InvalidData);
        }

        [Test]
        public void InvalidInputsDifferFromEmptySchedule()
        {
            var crew = new Installer[0];
            Check(Find(Pallets, 0, 1, 1, Open, crew), Outcome.Unavailable);
            Check(Find(Pallets, 0, 1, 1, null, crew), Outcome.InvalidData);
            Check(Find(Pallets, 0, 1, 1, Open, null), Outcome.InvalidData);
            Check(Find(Pallets, -1, 1, 1, Open, crew), Outcome.InvalidData);
            Check(Find(Pallets, 0, 0, 1, Open, crew), Outcome.InvalidData);
            Check(Find(Pallets, 0, 1, 0, Open, crew), Outcome.InvalidData);
            Check(Find(Pallets, 0, 1, 1, new[] { new Window(2, 1) }, crew), Outcome.InvalidData);
        }

        [Test]
        public void MinuteLimitDoesNotWrap()
        {
            const long end = long.MaxValue;
            var yard = new[] { new Window(end - 2, end) };
            var crew = new[] { On("A", 0, end) };
            Check(Find(Pallets, end - 1, 2, 1, yard, crew), Outcome.InvalidData);
            Check(Find(Pallets, 0, 3, 1, yard, crew), Outcome.Unavailable);
            Check(Find(Pallets, 0, 2, 1, yard, crew), Outcome.Found, end - 2, end);
        }
    }
}
