using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayReadingRoom;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and meeting IDs.
    public class B7407Tests
    {
        [TestCase(0, 10, 10)]
        [TestCase(12, 8, 12)]
        [TestCase(12, 9, 45)]
        [TestCase(20, 15, 45)]
        [TestCase(45, 15, 45)]
        [TestCase(46, 15, -1)]
        [TestCase(60, 1, -1)]
        [TestCase(10, 16, -1)]
        public void EarliestContinuousGap(int arrival, int duration, int expected)
        {
            var meetings = new[]
            {
                new Meeting("b", 25, 40), new Meeting("a", 20, 30),
                new Meeting("A", 25, 28), new Meeting("c", 40, 45),
                new Meeting("d", 60, 70), new Meeting("e", 0, 10)
            };
            var original = (Meeting[])meetings.Clone();
            var result = FindEarliest(Feature.Pallets, arrival, duration, 10, 60, meetings);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected < 0 ? Outcome.NoSlot : Outcome.Scheduled, result.Status);
            (long, long)? slot = expected < 0 ? null : ((long)expected, (long)expected + duration);
            Assert.AreEqual(slot, result.Slot);
            Assert.AreEqual(result, FindEarliest(Feature.Pallets, arrival, duration, 10, 60, meetings));
            Assert.AreEqual(original, meetings);
        }

        [Test]
        public void EmptyCalendarAndOverflowBoundary()
        {
            const long end = long.MaxValue;
            var empty = new Meeting[0];
            var result = FindEarliest(Feature.Pallets | Feature.Refrigeration, end - 1, 1, 0, end, empty);
            Assert.AreEqual((end - 1, end), result.Slot);
            var tooLong = FindEarliest(Feature.Pallets, end - 1, 2, 0, end, empty);
            Assert.AreEqual(Outcome.NoSlot, tooLong.Status);
            Assert.AreEqual(null, tooLong.Slot);
        }

        [Test]
        public void MeetingsCrossOpeningAndClosing()
        {
            var meetings = new[] { new Meeting("x", 5, 15), new Meeting("y", 25, 35) };
            Assert.AreEqual((15L, 25L), FindEarliest(Feature.Pallets, 0, 10, 10, 30, meetings).Slot);
            Assert.AreEqual(Outcome.NoSlot, FindEarliest(Feature.Pallets, 0, 11, 10, 30, meetings).Status);
        }

        [Test]
        public void CargoGatePrecedesCalendarValidation()
        {
            void Blocked(Feature? declared, Verdict expected)
            {
                var result = FindEarliest(declared, 0, 1, 0, 10, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(null, result.Status);
                Assert.AreEqual(null, result.Slot);
            }
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)9, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void InvalidCalendarEvenAfterAnAvailableGap()
        {
            void Invalid(long arrival, long duration, long open, long close, params Meeting[] meetings)
            {
                var result = FindEarliest(Feature.Pallets, arrival, duration, open, close, meetings);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.Slot);
            }
            Invalid(-1, 1, 0, 10);
            Invalid(0, 0, 0, 10);
            Invalid(0, -1, 0, 10);
            Invalid(0, 1, -1, 10);
            Invalid(0, 1, 10, 10);
            Invalid(0, 1, 11, 10);
            Invalid(0, 1, 0, 10, null);
            Invalid(0, 1, 0, 10, new Meeting(null, 5, 6));
            Invalid(0, 1, 0, 10, new Meeting(" ", 5, 6));
            Invalid(0, 1, 0, 10, new Meeting("a", -1, 6));
            Invalid(0, 1, 0, 10, new Meeting("a", 5, 5));
            Invalid(0, 1, 0, 10, new Meeting("a", 6, 5));
            Invalid(0, 1, 0, 10, new Meeting("a", 5, 6), new Meeting("a", 20, 25));
        }
    }
}
