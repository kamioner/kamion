using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PickupWindow;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario data below are synthetic simulation minutes.
    public class B2303Tests
    {
        static readonly Window[] Hours = { new Window("A", 0, 60) };
        static readonly Interval[] Free = Array.Empty<Interval>();

        static void Expect(Result result, Outcome status, string id = null, long? start = null, long? end = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.WindowId);
            Assert.AreEqual(start, result.Start);
            Assert.AreEqual(end, result.End);
        }

        [Test]
        public void DeclarationGatesPlanning()
        {
            Expect(Find(null, 0, 0, 10, Hours, Free), Outcome.Unknown);
            Expect(Find(Feature.None, 0, 0, 10, Hours, Free), Outcome.Incompatible);
            Expect(Find(Feature.Pallets, 0, 0, 10, Hours, Free), Outcome.Found, "A", 0, 10);
        }

        [Test]
        public void CannotCombineGapsButMayFinishAtCloseOrBreak()
        {
            var pauses = new[] { new Interval(25, 35) };
            Expect(Find(Feature.Pallets, 0, 0, 30, Hours, pauses), Outcome.NoWindow);
            Expect(Find(Feature.Pallets, 0, 0, 25, Hours, pauses), Outcome.Found, "A", 0, 25);
            Expect(Find(Feature.Pallets, 1, 0, 25, Hours, pauses), Outcome.Found, "A", 35, 60);
        }

        [Test]
        public void EarliestThenOrdinalWithoutReorderingInput()
        {
            var windows = new[] { new Window("a", 0, 60), new Window("Z", 5, 50), new Window("A", 41, 60) };
            var pauses = new[] { new Interval(20, 40), new Interval(10, 30) };
            Expect(Find(Feature.Pallets, 0, 8, 10, windows, pauses), Outcome.Found, "Z", 40, 50);
            Assert.AreEqual("a", windows[0].Id);
            Assert.AreEqual(20L, pauses[0].From);
            Expect(Find(Feature.Pallets, 0, 8, 10, Hours, Free), Outcome.Found, "A", 8, 18);
        }

        [Test]
        public void MissingInvalidAndEmptyAreDistinct()
        {
            Expect(Find(Feature.Pallets, null, 0, 10, Hours, Free), Outcome.Unknown);
            Expect(Find(Feature.Pallets, 0, 0, 10, Hours, null), Outcome.Unknown);
            Expect(Find(Feature.Pallets, 0, 0, 0, Hours, Free), Outcome.Invalid);
            Expect(Find(Feature.Pallets, 0, 0, 10, Array.Empty<Window>(), Free), Outcome.NoWindow);
            Expect(Find(Feature.Pallets, 0, 0, 10, new[] { new Window("A", 60, 0) }, Free), Outcome.Invalid);
            Expect(Find(Feature.Pallets, 0, 0, 10, Hours, new[] { new Interval(5, 5) }), Outcome.Invalid);
        }

        [Test]
        public void CheckedEndAfterWaiting()
        {
            const long max = long.MaxValue;
            var late = new[] { new Window("L", 0, max) };
            Expect(Find(Feature.Pallets, max - 10, 0, 10, late, Free), Outcome.Found, "L", max - 10, max);
            Expect(Find(Feature.Pallets, max - 9, 0, 10, late, Free), Outcome.Overflow);
            Expect(Find(Feature.Pallets, 0, 0, 10, late, new[] { new Interval(0, max - 1) }), Outcome.Overflow);
        }
    }
}
