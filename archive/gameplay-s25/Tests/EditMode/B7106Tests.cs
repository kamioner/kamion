using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileTare;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample weights and counts.
    public class B7106Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Crate Box(string id, long gross, long tare = 50, string type = "A", long count = 2)
            => new Crate(id, gross, tare, new[] { (type, count) });

        [Test]
        public void MixedTilesKeepReadingOrderAndIncludeBothLimits()
        {
            var catalog = new[] { ("A", 100L), ("a", 30L) };
            var items = new[] { ("A", 2L), ("a", 1L) };
            var crates = new[] {
                new Crate("Z", 269, 50, items), new Crate("B", 270, 50, items),
                new Crate("C", 280, 50, items), new Crate("D", 290, 50, items),
                new Crate("A", 291, 50, items)
            };
            var first = Check(Pallets | CargoFit.Feature.Refrigeration, catalog, crates, 10);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            CollectionAssert.AreEqual(new[] { ("Z", -11L), ("B", -10L), ("C", 0L), ("D", 10L), ("A", 11L) },
                first.Result.Differences);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, first.Result.OutsideTolerance);
            var repeat = Check(Pallets | CargoFit.Feature.Refrigeration, catalog, crates, 10);
            CollectionAssert.AreEqual(first.Result.Differences, repeat.Result.Differences);
            CollectionAssert.AreEqual(first.Result.OutsideTolerance, repeat.Result.OutsideTolerance);
            CollectionAssert.AreEqual(new[] { ("A", 2L), ("a", 1L) }, items);
            CollectionAssert.AreEqual(new[] { ("A", 100L), ("a", 30L) }, catalog);
            Assert.AreEqual("Z", crates[0].Id);
        }

        [Test]
        public void ZeroToleranceRequiresExactMass()
        {
            var report = Check(Pallets, new[] { ("A", 100L) },
                new[] { Box("x", 250), Box("X", 251) }, 0).Result;
            CollectionAssert.AreEqual(new[] { "X" }, report.OutsideTolerance);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var check = Check(declared, null, null, -1);
            Assert.AreEqual(expected, check.Status);
            Assert.IsNull(check.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReferences()
        {
            var catalog = new[] { ("A", 100L) };
            var boxes = new[] { Box("x", 250) };
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, boxes, 0));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, catalog, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, catalog, boxes, -1));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { ("A", 1L), ("A", 2L) }, boxes, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { (" ", 1L) }, boxes, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { ("A", 0L) }, boxes, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { boxes[0], boxes[0] }, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { Box(" ", 0) }, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { Box("x", -1) }, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { Box("x", 0, -1) }, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { Box("x", 0, count: 0) }, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { Box("x", 0, type: "a") }, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, catalog, new[] { new Crate("x", 0, 0, null) }, 0));
        }

        [Test]
        public void ChecksProductAndAdditionAtLongLimit()
        {
            var catalog = new[] { ("A", long.MaxValue) };
            Assert.Throws<OverflowException>(() => Check(Pallets, catalog, new[] { Box("x", 0, 0) }, 0));
            Assert.Throws<OverflowException>(() => Check(Pallets, catalog, new[] { Box("x", 0, 1, count: 1) }, 0));
            var result = Check(Pallets, catalog, new[] { Box("x", 0, 0, count: 1) }, long.MaxValue).Result;
            Assert.AreEqual(-long.MaxValue, result.Differences[0].DifferenceG);
            Assert.IsEmpty(result.OutsideTolerance);
        }
    }
}
