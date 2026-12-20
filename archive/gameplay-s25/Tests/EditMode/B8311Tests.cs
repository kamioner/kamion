using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    // WORKING_VALUE: all example widths in mm.
    public sealed class B8311Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static readonly (string, long)[] One = { ("A", 10L) };

        [Test]
        public void ExactFitSkipsNarrowShelfAndRepeatsWithoutMutation()
        {
            var shelves = new[] { ("z", 10L), ("a", 2L), ("Z", 5L) };
            var series = new[] { ("b", 6L), ("B", 4L), ("a", 5L) };
            var originalShelves = (Array)shelves.Clone();
            var originalSeries = (Array)series.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = ArchiveShelfFit.Check(P | CargoFit.Feature.LooseBulk, shelves, series);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.IsTrue(result.Plan.Fits);
                Assert.IsNull(result.Plan.FirstUnplacedId);
                Assert.AreEqual(3, result.Plan.Placements.Count);
                Assert.AreEqual(("b", "z", 0L), result.Plan.Placements[0]);
                Assert.AreEqual(("B", "z", 6L), result.Plan.Placements[1]);
                Assert.AreEqual(("a", "Z", 0L), result.Plan.Placements[2]);
                CollectionAssert.AreEqual(originalShelves, shelves);
                CollectionAssert.AreEqual(originalSeries, series);
            }
        }

        [Test]
        public void CannotCombineFreeSegments()
        {
            var plan = ArchiveShelfFit.Check(P, new[] { ("x", 6L), ("y", 6L) },
                new[] { ("first", 3L), ("blocked", 7L), ("last", 1L) }).Plan;
            Assert.IsFalse(plan.Fits);
            Assert.AreEqual("blocked", plan.FirstUnplacedId);
            Assert.AreEqual(1, plan.Placements.Count);
            Assert.AreEqual(("first", "x", 0L), plan.Placements[0]);
        }

        [Test]
        public void NeverReturnsToEarlierSpace()
        {
            var plan = ArchiveShelfFit.Check(P, new[] { ("x", 10L), ("y", 6L) },
                new[] { ("a", 6L), ("b", 6L), ("c", 4L) }).Plan;
            Assert.AreEqual(("b", "y", 0L), plan.Placements[1]);
            Assert.AreEqual("c", plan.FirstUnplacedId);
        }

        [Test]
        public void MaximumWidthDoesNotWrap()
        {
            var plan = ArchiveShelfFit.Check(P, new[] { ("x", long.MaxValue), ("y", 2L) },
                new[] { ("a", long.MaxValue - 1), ("b", 2L) }).Plan;
            Assert.IsTrue(plan.Fits);
            Assert.AreEqual(("b", "y", 0L), plan.Placements[1]);
        }

        [Test]
        public void EmptyLists()
        {
            var empty = Array.Empty<(string, long)>();
            Assert.IsTrue(ArchiveShelfFit.Check(P, empty, empty).Plan.Fits);
            Assert.AreEqual("A", ArchiveShelfFit.Check(P, empty, One).Plan.FirstUnplacedId);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = ArchiveShelfFit.Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var unsupported = ArchiveShelfFit.Check((CargoFit.Feature)8, One, One);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Plan);
            var blocked = ArchiveShelfFit.Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenAfterImpossibleSeries()
        {
            var duplicate = new[] { ("d", 11L), ("d", 2L) };
            Assert.Throws<ArgumentNullException>(() => ArchiveShelfFit.Check(P, null, One));
            Assert.Throws<ArgumentNullException>(() => ArchiveShelfFit.Check(P, One, null));
            Assert.Throws<ArgumentException>(() => ArchiveShelfFit.Check(P, duplicate, One));
            Assert.Throws<ArgumentException>(() => ArchiveShelfFit.Check(P, One, duplicate));
            Assert.Throws<ArgumentException>(() => ArchiveShelfFit.Check(P, new[] { (" ", 1L) }, One));
            Assert.Throws<ArgumentException>(() => ArchiveShelfFit.Check(P, One, new[] { ((string)null, 1L) }));
            Assert.Throws<ArgumentException>(() => ArchiveShelfFit.Check(P, One, new[] { (" x", 1L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ArchiveShelfFit.Check(P, new[] { ("x", 0L) }, One));
            Assert.Throws<ArgumentOutOfRangeException>(() => ArchiveShelfFit.Check(P, One, new[] { ("x", -1L) }));
        }
    }
}
