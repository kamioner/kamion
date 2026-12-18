using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoMidnight;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes, IDs and PLN amounts in grosze.
    public class B6215Tests
    {
        private const CargoFit.Feature Both = Pallets | Refrigeration;
        private static readonly Run[] NoRuns = new Run[0];
        private static readonly Receipt[] NoReceipts = new Receipt[0];

        [Test]
        public void AdjacentDaysSplitRunAndBookMidnightOnce()
        {
            var runs = new[] { new Run("b", 1430, 1460), new Run("a", 0, 12), new Run("c", 1460, 1470) };
            var payments = new[] { new Receipt("b", 1440, 300), new Receipt("a", 1439, 125),
                new Receipt("B", 1440, 25), new Receipt("c", 2880, 99) };
            var first = Summarize(Both, 0, runs, payments);
            Assert.AreEqual((Compatible, Outcome.Reported, 22L, 125L), first);
            Assert.AreEqual((Compatible, Outcome.Reported, 30L, 325L), Summarize(Both, 1, runs, payments));
            Assert.AreEqual(first, Summarize(Both, 0, runs, payments));
            Assert.AreEqual("b", runs[0].Id);
            Assert.AreEqual("b", payments[0].Id);
        }

        [Test]
        public void ClipBothEndsAndExcludeTouchingDays()
        {
            Assert.AreEqual((Compatible, Outcome.Reported, 1440L, 0L),
                Summarize(Both, 1, new[] { new Run("x", 1, long.MaxValue) }, NoReceipts));
            Assert.AreEqual((Compatible, Outcome.Reported, 0L, 0L),
                Summarize(Both, 1, new[] { new Run("x", 0, 1440), new Run("y", 2880, 2881) }, NoReceipts));
        }

        [Test]
        public void FitBeforeValidation()
        {
            Assert.AreEqual((Unknown, Outcome.Blocked, 0L, 0L), Summarize(null, -1, null, null));
            Assert.AreEqual((Incompatible, Outcome.Blocked, 0L, 0L), Summarize(Pallets, -1, null, null));
            Assert.AreEqual((Incompatible, Outcome.Blocked, 0L, 0L), Summarize(Refrigeration, -1, null, null));
            Assert.AreEqual((Compatible, Outcome.Reported, 0L, 0L), Summarize(Both, 0, NoRuns, NoReceipts));
        }

        [Test]
        public void RejectInvalidRuns()
        {
            var bad = (Compatible, Outcome.InvalidData, 0L, 0L);
            Assert.AreEqual(bad, Summarize(Both, 0, null, NoReceipts));
            foreach (var run in new[] { new Run(" ", 5, 6), new Run("y", -1, 0), new Run("y", 5, 5),
                new Run("y", 7, 6), new Run("x", 5, 6), new Run("y", 3, 5) })
                Assert.AreEqual(bad, Summarize(Both, 0, new[] { new Run("x", 1, 4), run }, NoReceipts));
        }

        [Test]
        public void RejectInvalidReceiptsWithoutPartialReport()
        {
            var bad = (Compatible, Outcome.InvalidData, 0L, 0L);
            Assert.AreEqual(bad, Summarize(Both, 0, NoRuns, null));
            foreach (var payment in new[] { new Receipt(null, 0, 1), new Receipt("y", -1, 1),
                new Receipt("y", 1, 0), new Receipt("y", 1, -1), new Receipt("x", 1, 2),
                new Receipt("y", 1, long.MaxValue) })
                Assert.AreEqual(bad, Summarize(Both, 0, new[] { new Run("a", 0, 1) },
                    new[] { new Receipt("x", 0, 1), payment }));
        }

        [Test]
        public void CheckDayAndMoneyLimits()
        {
            long limit = long.MaxValue / 1440;
            foreach (long day in new[] { -1L, limit, long.MaxValue })
                Assert.AreEqual((Compatible, Outcome.InvalidData, 0L, 0L), Summarize(Both, day, NoRuns, NoReceipts));
            Assert.AreEqual((Compatible, Outcome.Reported, 1L, long.MaxValue),
                Summarize(Both, limit - 1, new[] { new Run("a", limit * 1440 - 1, long.MaxValue) },
                    new[] { new Receipt("b", limit * 1440 - 1, long.MaxValue), new Receipt("c", 0, 1) }));
        }
    }
}
