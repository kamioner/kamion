using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LaneQuietWindow;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example schedules use absolute simulation minutes.
    public class B5709Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void NestedAndTouchingBlocksLeaveExactGapWithoutReorderingInput()
        {
            var blocks = new[] { new Block("last", 90, 100), new Block("inner", 45, 50),
                new Block("outer", 30, 65), new Block("next", 65, 70), new Block("A", 30, 40) };
            var original = (Block[])blocks.Clone();
            var result = Find(Pallets, 25, 150, 20, blocks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(70L, result.Start);
            Assert.AreEqual(45L, result.Wait);
            Assert.AreEqual(result, Find(Pallets, 25, 150, 20, blocks));
            CollectionAssert.AreEqual(original, blocks);
        }

        [Test]
        public void EndOfBlockAndStartOfNextAreAllowedBoundaries()
        {
            var result = Find(Pallets | CargoFit.Feature.Refrigeration, 1435, 1455, 20,
                new[] { new Block("a", 1400, 1435), new Block("A", 1455, 1500) });
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(1435L, result.Start);
            Assert.AreEqual(0L, result.Wait);
        }

        [Test]
        public void ArrivalInsideBlockCanFinishAtClosing()
        {
            var result = Find(Pallets, 10, 30, 10, new[] { new Block("x", 5, 20) });
            Assert.AreEqual(20L, result.Start);
            Assert.AreEqual(10L, result.Wait);
        }

        [Test]
        public void EmptyCalendarAllowsMaximumDuration()
        {
            var result = Find(Pallets, 0, long.MaxValue, long.MaxValue, new Block[0]);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual(0L, result.Start);
            Assert.AreEqual(0L, result.Wait);
        }

        static void NoResult(Outcome? expected, (CargoFit.Verdict Verdict, Outcome? Status,
            long? Start, long? Wait) result, CargoFit.Verdict verdict = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Start);
            Assert.IsNull(result.Wait);
        }

        [Test]
        public void SeparateShortGapsCannotBeAdded()
        {
            NoResult(Outcome.NoSpace, Find(Pallets, 0, 30, 11, new[] { new Block("x", 10, 20) }));
        }

        [Test]
        public void ClosedRampAndOverflowCannotYieldSlots()
        {
            NoResult(Outcome.NoSpace, Find(Pallets, 5, 5, 1, new Block[0]));
            NoResult(Outcome.NoSpace, Find(Pallets, 6, 5, 1, new Block[0]));
            NoResult(Outcome.NoSpace, Find(Pallets, long.MaxValue - 1, long.MaxValue, 2, new Block[0]));
            NoResult(Outcome.NoSpace, Find(Pallets, 1, 5, 1, new[] { new Block("x", 0, long.MaxValue) }));
        }

        [Test]
        public void RejectsInvalidTimesAndMissingCalendar()
        {
            NoResult(Outcome.InvalidData, Find(Pallets, -1, 10, 1, new Block[0]));
            NoResult(Outcome.InvalidData, Find(Pallets, 0, -1, 1, new Block[0]));
            NoResult(Outcome.InvalidData, Find(Pallets, 0, 10, 0, new Block[0]));
            NoResult(Outcome.InvalidData, Find(Pallets, 0, 10, -1, new Block[0]));
            NoResult(Outcome.InvalidData, Find(Pallets, 0, 10, 1, null));
        }

        [Test]
        public void ValidatesEveryDefinitionEvenAfterClosing()
        {
            foreach (var bad in new[] { new Block(null, 10, 11), new Block(" ", 10, 11),
                new Block("a", 12, 13), new Block("b", -1, 2), new Block("b", 9, 9),
                new Block("b", 11, 10) })
                NoResult(Outcome.InvalidData, Find(Pallets, 0, 5, 1, new[] { new Block("a", 7, 8), bad }));
        }

        [Test]
        public void CargoVerdictPrecedesScheduling()
        {
            NoResult(null, Find(null, 0, 5, 1, new Block[0]), CargoFit.Verdict.Unknown);
            NoResult(null, Find((CargoFit.Feature)8, 0, 5, 1, null), CargoFit.Verdict.Unknown);
            NoResult(null, Find(CargoFit.Feature.None, 0, 5, 1, new Block[0]), CargoFit.Verdict.Incompatible);
        }
    }
}
