using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CurlingSheetSpan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lengths in mm.
    public class B10007Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReportsPairsAndShortagesInLengthOrder()
        {
            var result = Assign(Pallets,
                new[] { ("D", 50L), ("B", 30L), ("C", 40L), ("A", 20L) },
                new[] { ("late", 40L, 50L), ("early", 20L, 30L), ("expired", 1L, 20L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", "early"), ("C", "late") }, result.Result.Pairs);
            CollectionAssert.AreEqual(new[] { "B", "D" }, result.Result.Missing);
            Assert.IsFalse(result.Result.Complete);
        }

        [Test]
        public void SavesUniversalCoverForLongestSheet()
        {
            var plan = Assign(Pallets, new[] { ("long", long.MaxValue - 1), ("short", 10L) },
                new[] { ("A", 1L, long.MaxValue), ("Z", 10L, 11L) }).Result;
            CollectionAssert.AreEqual(new[] { ("short", "Z"), ("long", "A") }, plan.Pairs);
            Assert.IsTrue(plan.Complete);
        }

        [Test]
        public void BreaksTiesOrdinallyWithoutMutatingInputs()
        {
            var sheets = new[] { ("a", 9L), ("Z", 9L), ("b", 9L) };
            var covers = new[] { ("x", 1L, 12L), ("Y", 2L, 12L) };
            var originalSheets = sheets.Clone();
            var originalCovers = covers.Clone();
            for (int i = 0; i < 2; i++)
            {
                var plan = Assign(Pallets, sheets, covers).Result;
                CollectionAssert.AreEqual(new[] { ("Z", "Y"), ("a", "x") }, plan.Pairs);
                CollectionAssert.AreEqual(new[] { "b" }, plan.Missing);
            }
            CollectionAssert.AreEqual((Array)originalSheets, sheets);
            CollectionAssert.AreEqual((Array)originalCovers, covers);
        }

        [Test]
        public void RejectsInvalidManifests()
        {
            var sheets = new[] { ("S", 1L) };
            var covers = new[] { ("C", 1L, 2L) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, covers));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, sheets, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 1L) }, covers));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("S", 0L) }, covers));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { sheets[0], sheets[0] }, covers));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, sheets, new[] { covers[0], covers[0] }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, sheets, new[] { ("", 1L, 2L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, sheets, new[] { ("C", 0L, 2L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, sheets, new[] { ("C", 2L, 2L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, sheets, new[] { ("C", 3L, 2L) }));
        }

        [Test]
        public void ChecksPalletsBeforeReadingInputs()
        {
            var unknown = Assign(null, null, null);
            var incompatible = Assign(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void ExcludesUpperLimitEvenAtLongMax()
        {
            var plan = Assign(Pallets, new[] { ("S", long.MaxValue) },
                new[] { ("C", 1L, long.MaxValue) }).Result;
            Assert.IsEmpty(plan.Pairs);
            CollectionAssert.AreEqual(new[] { "S" }, plan.Missing);
        }
    }
}
