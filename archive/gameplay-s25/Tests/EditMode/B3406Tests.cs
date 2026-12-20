using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritLoaderSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne minuty scenariusza.
    public class B3406Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        static void Expect((Outcome Status, long? StartMinute, long? EndMinute) actual,
            Outcome status, long? start = null, long? end = null)
        {
            Assert.AreEqual(status, actual.Status);
            Assert.AreEqual(start, actual.StartMinute);
            Assert.AreEqual(end, actual.EndMinute);
        }

        [Test]
        public void StartsOnArrival()
        {
            Expect(Find(Bulk | CargoFit.Feature.Pallets, 12, 50, 8,
                new[] { new Block("early", 0, 12), new Block("late", 50, 60) }),
                Outcome.Scheduled, 12, 20);
        }

        [Test]
        public void ExactGapAndUnchangedInput()
        {
            var blocks = new[] { new Block("B", 25, 40), new Block("A", 5, 15) };
            Expect(Find(Bulk, 10, 40, 10, blocks), Outcome.Scheduled, 15, 25);
            Assert.AreEqual("B", blocks[0].Id);
            Assert.AreEqual("A", blocks[1].Id);
        }

        [Test]
        public void NestedDowntimeDoesNotShortenReservation()
        {
            Expect(Find(Bulk, 10, 50, 10,
                new[] { new Block("reservation", 5, 40), new Block("stop", 12, 16) }),
                Outcome.Scheduled, 40, 50);
        }

        [Test]
        public void MergesChainAndTouchingBlocks()
        {
            Expect(Find(Bulk, 0, 60, 10, new[] {
                new Block("Z", 5, 20), new Block("A", 5, 10),
                new Block("a", 19, 30), new Block("B", 30, 35) }),
                Outcome.Scheduled, 35, 45);
        }

        [Test]
        public void CannotCombineShortGaps()
        {
            Expect(Find(Bulk, 0, 20, 10, new[] { new Block("R", 9, 11) }), Outcome.NoSlot);
        }

        [Test]
        public void ClosingAndOverflowBoundaries()
        {
            var empty = new Block[0];
            Expect(Find(Bulk, 10, 10, 1, empty), Outcome.NoSlot);
            Expect(Find(Bulk, 11, 10, 1, empty), Outcome.NoSlot);
            Expect(Find(Bulk, long.MaxValue - 1, long.MaxValue, 2, empty), Outcome.NoSlot);
            Expect(Find(Bulk, long.MaxValue - 1, long.MaxValue, 1, empty),
                Outcome.Scheduled, long.MaxValue - 1, long.MaxValue);
        }

        [Test]
        public void CargoFitPrecedesScheduling()
        {
            Expect(Find(null, 0, 30, 5, null), Outcome.Unknown);
            Expect(Find((CargoFit.Feature)8, 0, 30, 5, null), Outcome.Unknown);
            Expect(Find(CargoFit.Feature.None, 0, 30, 5, null), Outcome.Incompatible);
        }

        [Test]
        public void InvalidTimesAndMissingCalendar()
        {
            var empty = new Block[0];
            Expect(Find(Bulk, -1, 20, 5, empty), Outcome.InvalidInput);
            Expect(Find(Bulk, 0, -1, 5, empty), Outcome.InvalidInput);
            Expect(Find(Bulk, 0, 20, 0, empty), Outcome.InvalidInput);
            Expect(Find(Bulk, 0, 20, -1, empty), Outcome.InvalidInput);
            Expect(Find(Bulk, 0, 20, 5, null), Outcome.InvalidInput);
        }

        [Test]
        public void ValidatesEntireCalendarBeforeReturning()
        {
            foreach (var bad in new[] {
                new Block(null, 30, 40), new Block(" ", 30, 40), new Block("R", 30, 40),
                new Block("S", -1, 1), new Block("S", 4, 4), new Block("S", 5, 4) })
                Expect(Find(Bulk, 0, 20, 5, new[] { new Block("R", 10, 12), bad }),
                    Outcome.InvalidInput);
        }
    }
}
