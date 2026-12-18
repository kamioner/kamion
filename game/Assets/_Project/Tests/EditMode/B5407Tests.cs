using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PipeDockWindows;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B5407Tests
    {
        private static Window[] Span(long from, long until) =>
            new[] { new Window("a", from, until) };

        [Test]
        public void BothCalendarsMergeAcrossMidnightWithoutReordering()
        {
            var crew = new[] { new Window("b", 1440, 1450), new Window("a", 1430, 1440) };
            var truck = new[] { new Window("A", 1443, 1460), new Window("a", 1435, 1443) };
            var originalCrew = crew.Clone();
            var originalTruck = truck.Clone();
            var result = Find(Feature.Pallets | Feature.Refrigeration, 1432, 15, crew, truck);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(3L, result.WaitMinutes);
            Assert.AreEqual(result, Find(Feature.Pallets, 1432, 15, crew, truck));
            Assert.AreEqual(originalCrew, crew);
            Assert.AreEqual(originalTruck, truck);
        }

        [Test]
        public void SkipsExpiredAndShortIntersectionsThenTakesFirstFit()
        {
            var crew = new[] { new Window("z", 50, 80), new Window("b", 0, 12),
                new Window("a", 20, 40) };
            var truck = new[] { new Window("x", 0, 5), new Window("y", 8, 22),
                new Window("z", 25, 80) };
            Assert.AreEqual(15L, Find(Feature.Pallets, 10, 5, crew, truck).WaitMinutes);
        }

        [Test]
        public void NestedAndOverlappingWindowsNeverShortenAvailability()
        {
            var crew = new[] { new Window("a", 1, 10), new Window("b", 1, 2),
                new Window("c", 4, 6), new Window("d", 9, 15) };
            Assert.AreEqual(0L, Find(Feature.Pallets, 3, 12, crew, Span(0, 15)).WaitMinutes);
        }

        [Test]
        public void GapsCannotBeSpentLoading()
        {
            var split = new[] { new Window("a", 0, 5), new Window("b", 6, 11) };
            var full = Span(0, 11);
            var result = Find(Feature.Pallets, 0, 6, split, full);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsNull(result.WaitMinutes);
            Assert.IsNull(Find(Feature.Pallets, 0, 6, full, split).WaitMinutes);
        }

        [Test]
        public void EmptyAndExclusiveEndpointsGiveNoSlot()
        {
            var full = Span(0, 10);
            Assert.IsNull(Find(Feature.Pallets, 0, 1, Array.Empty<Window>(), full).WaitMinutes);
            Assert.IsNull(Find(Feature.Pallets, 10, 1, full, full).WaitMinutes);
            Assert.IsNull(Find(Feature.Pallets, 0, 1, full, Span(10, 11)).WaitMinutes);
        }

        [Test]
        public void ExtremeTimesDoNotWrap()
        {
            const long max = long.MaxValue;
            var late = Span(max - 1, max);
            Assert.AreEqual(max - 1, Find(Feature.Pallets, 0, 1, late, late).WaitMinutes);
            Assert.IsNull(Find(Feature.Pallets, 0, 2, late, late).WaitMinutes);
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, max, 1, late, late));
        }

        [Test]
        public void CargoGatePrecedesAllScheduleAccess()
        {
            Assert.AreEqual((Verdict.Unknown, (long?)null), Find(null, -1, 0, null, null));
            Assert.AreEqual((Verdict.Unknown, (long?)null), Find((Feature)9, -1, 0, null, null));
            Assert.AreEqual((Verdict.Incompatible, (long?)null), Find(Feature.None, -1, 0, null, null));
        }

        [Test]
        public void RejectsInvalidTimesAndMissingCalendars()
        {
            var ok = Span(0, 5);
            Assert.Throws<ArgumentNullException>(() => Find(Feature.Pallets, 0, 1, null, ok));
            Assert.Throws<ArgumentNullException>(() => Find(Feature.Pallets, 0, 1, ok, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, -1, 1, ok, ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, 0, 0, ok, ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, 0, -1, ok, ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, 0, 1, Span(-1, 2), ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, 0, 1, ok, Span(3, 3)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Feature.Pallets, 0, 1, ok, Span(4, 3)));
        }

        [Test]
        public void ValidatesEveryIdEvenAfterAFeasibleSlot()
        {
            var ok = Span(0, 5);
            foreach (var id in new[] { null, "", " ", " a", "a" })
            {
                var invalid = new[] { ok[0], new Window(id, 6, 7) };
                Assert.Throws<ArgumentException>(() => Find(Feature.Pallets, 0, 1, ok, invalid));
            }
        }
    }
}
