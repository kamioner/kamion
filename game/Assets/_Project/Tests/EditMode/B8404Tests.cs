using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmTrayLoad;

namespace Game.Tests.EditMode
{
    // Fictional scenario values: WORKING_VALUE.
    public class B8404Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FirstFitRespectsSlotsAndReturnsToEarlierTray()
        {
            var trays = new[] { ("Z", 2, 10L, 50L), ("A", 1, 5L, 100L), ("B", 1, 7L, 100L) };
            var items = new[] { ("z", 30L), ("x", 20L), ("a", 10L), ("b", 1L) };
            var (status, load) = Pack(Pallets | CargoFit.Feature.Refrigeration, trays, items);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.AreEqual(3, load.Layout.Count);
            Assert.AreEqual("Z", load.Layout[0].TrayId);
            Assert.AreEqual(new[] { "z", "a" }, load.Layout[0].CassetteIds);
            Assert.AreEqual(50L, load.Layout[0].GrossG);
            Assert.AreEqual(new[] { "x" }, load.Layout[1].CassetteIds);
            Assert.AreEqual(25L, load.Layout[1].GrossG);
            Assert.AreEqual(new[] { "b" }, load.Layout[2].CassetteIds);
            Assert.AreEqual(8L, load.Layout[2].GrossG);
            Assert.IsEmpty(load.SkippedIds);
        }

        [Test]
        public void RejectedHeavyCassetteLeavesSlotForExactFit()
        {
            var load = Pack(Pallets, new[] { ("T", 1, 8L, 10L) },
                new[] { ("Z", 3L), ("L", 2L), ("A", 1L) }).Load;
            Assert.AreEqual(new[] { "Z", "A" }, load.SkippedIds);
            Assert.AreEqual(new[] { "L" }, load.Layout[0].CassetteIds);
            Assert.AreEqual(10L, load.Layout[0].GrossG);
        }

        [Test]
        public void ExtremeMassDoesNotWrap()
        {
            var load = Pack(Pallets, new[] { ("T", 2, 1L, long.MaxValue) },
                new[] { ("X", long.MaxValue), ("Y", long.MaxValue - 1) }).Load;
            Assert.AreEqual(new[] { "X" }, load.SkippedIds);
            Assert.AreEqual(long.MaxValue, load.Layout[0].GrossG);
        }

        [Test]
        public void EmptyInputsAreFeasible()
        {
            var empty = Pack(Pallets, new[] { ("T", 1, 4L, 4L) }, Array.Empty<(string, long)>()).Load;
            Assert.AreEqual(4L, empty.Layout[0].GrossG);
            Assert.IsEmpty(empty.Layout[0].CassetteIds);
            var none = Pack(Pallets, Array.Empty<(string, int, long, long)>(), new[] { ("X", 1L) }).Load;
            Assert.IsEmpty(none.Layout);
            Assert.AreEqual(new[] { "X" }, none.SkippedIds);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Pack(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Load);
            var invalid = Pack((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Load);
            var missing = Pack(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Load);
        }

        [Test]
        public void InvalidDefinitionsThrowEvenWhenNothingFits()
        {
            var tray = ("T", 1, 1L, 2L);
            var items = new[] { ("X", 3L) };
            Assert.Throws<ArgumentNullException>(() => Pack(Pallets, null, items));
            Assert.Throws<ArgumentNullException>(() => Pack(Pallets, new[] { tray }, null));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { tray, tray }, items));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { (" ", 1, 0L, 1L) }, items));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { tray }, new[] { items[0], items[0] }));
            Assert.Throws<ArgumentException>(() => Pack(Pallets, new[] { tray }, new[] { ("", 1L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, new[] { ("T", 0, 0L, 1L) }, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, new[] { ("T", 1, -1L, 1L) }, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, new[] { ("T", 1, 2L, 1L) }, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, new[] { ("T", 1, 0L, 0L) }, items));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Pallets, new[] { tray }, new[] { ("X", 0L) }));
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var trays = new[] { ("T", 1, 0L, 2L) };
            var items = new[] { ("x", 2L), ("X", 1L) };
            var first = Pack(Pallets, trays, items).Load;
            var second = Pack(Pallets, trays, items).Load;
            Assert.AreEqual(new[] { ("T", 1, 0L, 2L) }, trays);
            Assert.AreEqual(new[] { ("x", 2L), ("X", 1L) }, items);
            Assert.AreEqual(first.Layout[0].CassetteIds, second.Layout[0].CassetteIds);
            Assert.AreEqual(first.Layout[0].GrossG, second.Layout[0].GrossG);
            Assert.AreEqual(first.SkippedIds, second.SkippedIds);
        }
    }
}
