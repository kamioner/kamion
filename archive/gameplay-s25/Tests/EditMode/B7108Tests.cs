using System;
using Game.Gameplay;
using NUnit.Framework;
using Booking = Game.Gameplay.KilnTileRamp.Booking;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample schedules use absolute simulation minutes.
    public class B7108Tests
    {
        private static void ExpectSlot(long start, long end, long arrival, params Booking[] busy)
        {
            var result = KilnTileRamp.FindFirst(Feature.Pallets | Feature.Refrigeration,
                "new", 100, 200, arrival, end - start, busy);
            Assert.That(result.Verdict, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Slot.Value.Id, Is.EqualTo("new"));
            Assert.That(result.Slot.Value.StartMinute, Is.EqualTo(start));
            Assert.That(result.Slot.Value.EndMinute, Is.EqualTo(end));
        }

        [Test]
        public void StartsAtOpeningOrArrival()
        {
            ExpectSlot(100, 120, 50, new Booking("old", 10, 100));
            ExpectSlot(113, 133, 113, new Booking("later", 140, 180));
        }

        [Test]
        public void ExactGapAndExactClosingAreAllowed()
        {
            var a = new Booking("a", 90, 120);
            var b = new Booking("b", 140, 180);
            ExpectSlot(120, 140, 101, b, a);
            ExpectSlot(180, 200, 121, a, b);
        }

        [Test]
        public void MergesNestedOverlappingAndTouchingWithoutReorderingInput()
        {
            var busy = new[] { new Booking("z", 110, 150), new Booking("A", 110, 118),
                new Booking("a", 119, 122), new Booking("c", 160, 170), new Booking("b", 145, 160) };
            var original = (Booking[])busy.Clone();
            ExpectSlot(170, 190, 105, busy);
            ExpectSlot(170, 190, 105, busy);
            Assert.That(busy, Is.EqualTo(original));
            Array.Reverse(busy);
            ExpectSlot(170, 190, 105, busy);
        }

        [TestCase(100)]
        [TestCase(200)]
        [TestCase(201)]
        public void SeparateShortGapsCannotBeAdded(int arrival)
        {
            var result = KilnTileRamp.FindFirst(Feature.Pallets, "new", 100, 200, arrival, 21,
                new[] { new Booking("a", 120, 160), new Booking("b", 180, 230) });
            Assert.That(result.Verdict, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Slot, Is.Null);
        }

        [Test]
        public void NoWrapAtClockLimit()
        {
            const long max = long.MaxValue;
            var busy = new[] { new Booking("a", max - 10, max - 2) };
            var exact = KilnTileRamp.FindFirst(Feature.Pallets, "new", max - 10, max, max - 3, 2, busy);
            Assert.That(exact.Slot.Value.EndMinute, Is.EqualTo(max));
            var late = KilnTileRamp.FindFirst(Feature.Pallets, "new", max - 10, max, max - 3, 3, busy);
            Assert.That(late.Slot, Is.Null);
        }

        [Test]
        public void CargoGatePrecedesScheduleValidation()
        {
            void Check(Feature? declared, Verdict expected)
            {
                var result = KilnTileRamp.FindFirst(declared, null, 0, 0, -1, 0, null);
                Assert.That(result.Verdict, Is.EqualTo(expected));
                Assert.That(result.Slot, Is.Null);
            }
            Check(null, Verdict.Unknown);
            Check((Feature)9, Verdict.Unknown);
            Check(Feature.None, Verdict.Incompatible);
            Check(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenAfterFreeGap()
        {
            void Invalid(params Booking[] busy) =>
                Assert.Catch<ArgumentException>(() =>
                    KilnTileRamp.FindFirst(Feature.Pallets, "new", 0, 100, 0, 1, busy));
            Invalid(null);
            Invalid(default(Booking));
            Invalid(new Booking(" ", 40, 50));
            Invalid(new Booking("new", 40, 50));
            Invalid(new Booking("a", 40, 50), new Booking("a", 60, 70));
            Invalid(new Booking("a", -1, 5));
            Invalid(new Booking("a", 50, 50));
            Invalid(new Booking("a", 60, 50));
        }

        [TestCase(" ", 0, 10, 0, 1)]
        [TestCase("a", -1, 10, 0, 1)]
        [TestCase("a", 10, 10, 0, 1)]
        [TestCase("a", 11, 10, 0, 1)]
        [TestCase("a", 0, 10, -1, 1)]
        [TestCase("a", 0, 10, 0, 0)]
        [TestCase("a", 0, 10, 0, -1)]
        public void RejectsInvalidRequest(string id, int open, int close, int arrival, int duration)
        {
            Assert.Catch<ArgumentException>(() => KilnTileRamp.FindFirst(
                Feature.Pallets, id, open, close, arrival, duration, Array.Empty<Booking>()));
        }
    }
}
