using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IceCreamDockSlot;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixture data: WORKING_VALUE
    public class B3105Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        static Dock Ramp(string id, long open, long close, params Interval[] busy)
            => new Dock(id, new Interval(open, close), busy);

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Find(null, 0, -1, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Find(Feature.None, 0, -1, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Find(Feature.Pallets, 0, -1, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Find(Feature.Refrigeration, 0, -1, null).Status);
        }

        [Test]
        public void OverlapEndsAtClosingWithoutReorderingInput()
        {
            var busy = new[] { new Interval(15, 30), new Interval(5, 20), new Interval(7, 9) };
            var docks = new[] { Ramp("A", 31, 60), Ramp("B", 0, 40, busy) };
            var result = Find(Both, 6, 10, docks);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual("B", result.DockId);
            Assert.AreEqual(30L, result.Slot.Value.Start);
            Assert.AreEqual(40L, result.Slot.Value.End);
            Assert.AreEqual(15L, busy[0].Start);
            Assert.AreEqual("A", docks[0].Id);
        }

        [Test]
        public void AdjacentBlocksAndOrdinalTie()
        {
            var docks = new[] { Ramp("a", 0, 50), Ramp("Z", 5, 50,
                new Interval(-5, 10), new Interval(20, 55)) };
            var result = Find(Both, 10, 10, docks);
            Assert.AreEqual("Z", result.DockId);
            Assert.AreEqual(10L, result.Slot.Value.Start);
            Assert.AreEqual(20L, result.Slot.Value.End);
        }

        [Test]
        public void InvalidDataRejectsWholeSchedule()
        {
            var ok = Ramp("A", 0, 20);
            Assert.AreEqual(Outcome.InvalidInput, Find(Both, 0, -1, new[] { ok }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Both, 0, 0, new[] { ok }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Both, 0, 1, null).Status);
            foreach (var bad in new[] { ok, Ramp(" ", 0, 20), Ramp("B", 9, 8),
                Ramp("B", 0, 20, new Interval(4, 4)), Ramp("B", 0, 20, null) })
                Assert.AreEqual(Outcome.InvalidInput, Find(Both, 0, 1, new[] { ok, bad }).Status);
        }

        [Test]
        public void NoGapAndOverflow()
        {
            var result = Find(Both, 0, 10, new[] { Ramp("A", 0, 20, new Interval(9, 11)) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.AreEqual(null, result.Slot);
            Assert.AreEqual(null, result.DockId);
            var docks = new[] { Ramp("B", 0, long.MaxValue) };
            Assert.AreEqual(Outcome.NoSlot, Find(Both, long.MaxValue - 1, 2, docks).Status);
            Assert.AreEqual(long.MaxValue, Find(Both, long.MaxValue - 1, 1, docks).Slot.Value.End);
        }
    }
}
