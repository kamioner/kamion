using NUnit.Framework;
using static Game.Gameplay.GlazingRackCrane;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne minuty symulacji i identyfikatory.
    public sealed class B9008Tests
    {
        private static readonly Interval Shift = new Interval(100, 200);
        private static readonly Rack[] Load = { new Rack("b", 12), new Rack("B", 8) };

        private static void Check(Result result, int start)
        {
            Assert.AreEqual(Outcome.Reserved, result.Status);
            Assert.AreEqual(20, result.TotalMinutes);
            Assert.AreEqual(new Interval(start, start + 20), result.Slot);
        }

        [Test]
        public void EarliestGapAfterOverlappingAndAdjacentBreaks()
        {
            var pauses = new[] { new Interval(140, 150), new Interval(120, 135),
                new Interval(130, 140), new Interval(175, 180) };
            Check(Reserve(105, Shift, pauses, Load), 150);
        }

        [Test]
        public void EndsAtBreakStart()
        {
            Check(Reserve(105, Shift, new[] { new Interval(125, 200) }, Load), 105);
        }

        [Test]
        public void ArrivalBeforeShiftAndDuringBreak()
        {
            var pauses = new[] { new Interval(150, 180) };
            Check(Reserve(90, Shift, pauses, Load), 100);
            Check(Reserve(160, Shift, pauses, Load), 180);
        }

        [Test]
        public void CannotCombineShortGaps()
        {
            var result = Reserve(110, Shift, new[] { new Interval(125, 185) }, Load);
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.AreEqual(20, result.TotalMinutes);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void RejectsInvalidInputsEvenAfterAnAvailableGap()
        {
            var none = new Interval[0];
            Assert.AreEqual(Outcome.InvalidInput, Reserve(-1, Shift, none, Load).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, default, none, Load).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, null, Load).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, none, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, none, new Rack[0]).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, none, new[] { Load[0], Load[0] }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, none, new[] { new Rack(" ", 1) }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, none, new[] { new Rack("a", 0) }).Status);
            foreach (var pause in new[] { new Interval(99, 101), new Interval(180, 180), new Interval(190, 201) })
                Assert.AreEqual(Outcome.InvalidInput, Reserve(0, Shift, new[] { pause }, Load).Status);
        }

        [Test]
        public void DistinguishesOverflowFromLateArrival()
        {
            var none = new Interval[0];
            var huge = new[] { new Rack("a", int.MaxValue), Load[0] };
            Assert.AreEqual(Outcome.InvalidInput, Reserve(100, Shift, none, huge).Status);
            var shift = new Interval(0, int.MaxValue);
            Assert.AreEqual(Outcome.NoSlot, Reserve(int.MaxValue - 19, shift, none, Load).Status);
            Check(Reserve(int.MaxValue - 20, shift, none, Load), int.MaxValue - 20);
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var pauses = new[] { new Interval(170, 190), new Interval(110, 125) };
            var racks = (Rack[])Load.Clone();
            var original = (Interval[])pauses.Clone();
            Check(Reserve(100, Shift, pauses, racks), 125);
            Check(Reserve(100, Shift, pauses, racks), 125);
            CollectionAssert.AreEqual(original, pauses);
            CollectionAssert.AreEqual(Load, racks);
        }
    }
}
