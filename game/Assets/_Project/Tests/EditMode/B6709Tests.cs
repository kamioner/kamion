using NUnit.Framework;
using static Game.Gameplay.BowlingLeagueSlot;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class B6709Tests
    {
        // WORKING_VALUE: synthetic simulation minutes and declarations.
        private static readonly Window[] Hours = { new Window("open", 10, 100) };
        private static readonly Window[] Empty = System.Array.Empty<Window>();

        [Test]
        public void EndsExactlyAtFirstMatch()
        {
            var result = Find(Feature.Pallets | Feature.Refrigeration, 5, 20, Hours,
                new[] { new Window("league", 30, 60) });
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual((10L, 30L), result.Slot);
        }

        [Test]
        public void OverlapsAndTiesNeverMoveStartBackwards()
        {
            var matches = new[] { new Window("z", 40, 70), new Window("A", 40, 45),
                new Window("early", 20, 50), new Window("nested", 51, 55) };
            var original = (Window[])matches.Clone();
            var first = Find(Feature.Pallets, 11, 30, Hours, matches);
            Assert.AreEqual((70L, 100L), first.Slot);
            Assert.AreEqual(first, Find(Feature.Pallets, 11, 30, Hours, matches));
            Assert.IsTrue(System.Linq.Enumerable.SequenceEqual(original, matches));
        }

        [Test]
        public void ArrivalAtMatchEndCanStartImmediately()
        {
            Assert.AreEqual((60L, 67L), Find(Feature.Pallets, 60, 7, Hours,
                new[] { new Window("m", 15, 60) }).Slot);
        }

        [Test]
        public void MatchSpansClosureAndAdjacentShifts()
        {
            var hours = new[] { new Window("late", 1450, 1470), new Window("first", 10, 20),
                new Window("night", 1430, 1450) };
            var result = Find(Feature.Pallets, 15, 30, hours, new[] { new Window("m", 12, 1440) });
            Assert.AreEqual((1440L, 1470L), result.Slot);
            Assert.AreEqual("late", hours[0].Id);
        }

        [Test]
        public void CannotCombineSeparateGaps()
        {
            var result = Find(Feature.Pallets, 10, 41, Hours, new[] { new Window("m", 50, 60) });
            Assert.AreEqual(Outcome.Unavailable, result.Status);
            Assert.IsNull(result.Slot);
            Assert.AreEqual(Outcome.Unavailable, Find(Feature.Pallets, 0, 1, Empty, Empty).Status);
            Assert.AreEqual(Outcome.Unavailable, Find(Feature.Pallets, 0, 11,
                new[] { new Window("a", 0, 10), new Window("b", 11, 21) }, Empty).Status);
        }

        [Test]
        public void MaximumMinuteDoesNotWrap()
        {
            const long end = long.MaxValue;
            var hours = new[] { new Window("last", end - 5, end) };
            Assert.AreEqual((end - 5, end), Find(Feature.Pallets, 0, 5, hours, Empty).Slot);
            Assert.AreEqual(Outcome.Unavailable, Find(Feature.Pallets, end - 4, 5, hours, Empty).Status);
        }

        [Test]
        public void CargoVerdictPrecedesScheduling()
        {
            CheckRejected(null, Verdict.Unknown);
            CheckRejected((Feature)8, Verdict.Unknown);
            CheckRejected(Feature.None, Verdict.Incompatible);
            CheckRejected(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckRejected(Feature? declared, Verdict expected)
        {
            var result = Find(declared, 10, 5, Hours, Empty);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void RejectsInvalidInputsEvenAfterUsableWindow()
        {
            Invalid(-1, 1, Hours, Empty);
            Invalid(0, 0, Hours, Empty);
            Invalid(0, -1, Hours, Empty);
            Invalid(0, 1, null, Empty);
            Invalid(0, 1, Hours, null);
            Invalid(0, 1, Hours, new[] { new Window(" ", 1, 2) });
            Invalid(0, 1, Hours, new[] { new Window("m", -1, 2) });
            Invalid(0, 1, Hours, new[] { new Window("m", 2, 2) });
            Invalid(0, 1, new[] { Hours[0], new Window("bad", 200, 150) }, Empty);
            Invalid(0, 1, Hours, new[] { new Window("open", 1, 2) });
            Invalid(0, 1, Hours, new[] { new Window("m", 1, 2), new Window("m", 2, 3) });
        }

        private static void Invalid(long arrival, long duration, Window[] hours, Window[] matches)
        {
            var result = Find(Feature.Pallets, arrival, duration, hours, matches);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Slot);
        }
    }
}
