using System;
using NUnit.Framework;
using static Game.Gameplay.FoldCrateWashSlot;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic washer schedules and batches.
    public class B6309Tests
    {
        private static readonly Interval[] Empty = Array.Empty<Interval>();
        private static readonly Interval[] Shift = { new Interval("W", 10, 90) };

        [Test]
        public void PartialCycleEndsAtBreak()
        {
            var r = Find(F.Pallets | F.Refrigeration, 12, 21, 10, 3, 5,
                Shift, new[] { new Interval("P", 30, 40) });
            Assert.AreEqual(V.Compatible, r.Fit);
            Assert.AreEqual(Status.Scheduled, r.State);
            Assert.AreEqual(3L, r.Booking.Value.Cycles);
            Assert.AreEqual(12L, r.Booking.Value.Start);
            Assert.AreEqual(30L, r.Booking.Value.End);
        }

        [Test]
        public void SetupAlsoNeedsUninterruptedTime()
        {
            var r = Find(F.Pallets, 13, 30, 10, 3, 5, Shift,
                new[] { new Interval("P", 30, 40), new Interval("Q", 38, 45) });
            Assert.AreEqual(45L, r.Booking.Value.Start);
            Assert.AreEqual(63L, r.Booking.Value.End);
        }

        [Test]
        public void SeparateGapsCannotBeAdded()
        {
            var r = Find(F.Pallets, 0, 1, 1, 0, 31, Shift,
                new[] { new Interval("P", 40, 60) });
            Assert.AreEqual(Status.NoSlot, r.State);
            Assert.IsNull(r.Booking);
            Assert.AreEqual(Status.NoSlot, Find(F.Pallets, 0, 1, 1, 0, 1, Empty, Empty).State);
        }

        [Test]
        public void SpanningBreakAndTouchingShiftsAreRepeatable()
        {
            var w = new[] { new Interval("C", 50, 60), new Interval("A", 10, 20),
                new Interval("B", 30, 50) };
            var b = new[] { new Interval("Z", 35, 40), new Interval("a", 5, 35) };
            var first = Find(F.Pallets, 7, 2, 1, 0, 10, w, b);
            Assert.AreEqual(40L, first.Booking.Value.Start);
            Assert.AreEqual(60L, first.Booking.Value.End);
            Assert.AreEqual(first, Find(F.Pallets, 7, 2, 1, 0, 10, w, b));
            Assert.AreEqual("C", w[0].Id);
            Assert.AreEqual("Z", b[0].Id);
            Assert.AreEqual(first, Find(F.Pallets, 7, 2, 1, 0, 10,
                new[] { w[1], w[2], w[0] }, new[] { b[1], b[0] }));
        }

        [Test]
        public void CargoGatePrecedesPlanning()
        {
            Blocked(null, V.Unknown);
            Blocked((F)8, V.Unknown);
            Blocked(F.None, V.Incompatible);
            Blocked(F.LooseBulk, V.Incompatible);
        }

        private static void Blocked(F? declared, V expected)
        {
            var r = Find(declared, 0, 1, 1, 0, 1, Shift, Empty);
            Assert.AreEqual(expected, r.Fit);
            Assert.AreEqual(Status.CargoBlocked, r.State);
            Assert.IsNull(r.Booking);
        }

        [Test]
        public void RejectsBadCalendarsEvenAfterAnAvailableShift()
        {
            Invalid(null, Empty);
            Invalid(Shift, null);
            Invalid(Shift, new[] { default(Interval) });
            Invalid(Shift, new[] { new Interval(" ", 1, 2) });
            Invalid(new[] { Shift[0], new Interval("W", 100, 110) }, Empty);
            Invalid(Shift, new[] { Shift[0], Shift[0] });
            Invalid(new[] { new Interval("x", -1, 1) }, Empty);
            Invalid(Shift, new[] { new Interval("x", 4, 4) });
            Invalid(Shift, new[] { new Interval("x", 5, 4) });
        }

        private static void Invalid(Interval[] windows, Interval[] breaks)
        {
            var r = Find(F.Pallets, 0, 1, 1, 0, 1, windows, breaks);
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.IsNull(r.Booking);
        }

        [Test]
        public void RejectsInvalidQuantitiesAndOverflow()
        {
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, -1, 1, 1, 0, 1, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, 0, 0, 1, 0, 1, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, 0, 1, 0, 0, 1, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, 0, 1, 1, -1, 1, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, 0, 1, 1, 0, 0, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, 0, long.MaxValue, 1, 0, 2, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, 0, 1, 1, long.MaxValue, 1, Shift, Empty).State);
            Assert.AreEqual(Status.InvalidData, Find(F.Pallets, long.MaxValue, 1, 1, 0, 1, Shift, Empty).State);
        }

        [Test]
        public void ExactMaximumEndIsValid()
        {
            var r = Find(F.Pallets, long.MaxValue - 1, long.MaxValue, long.MaxValue, 0, 1,
                new[] { new Interval("W", 0, long.MaxValue) }, Empty);
            Assert.AreEqual(1L, r.Booking.Value.Cycles);
            Assert.AreEqual(long.MaxValue, r.Booking.Value.End);
        }
    }
}
