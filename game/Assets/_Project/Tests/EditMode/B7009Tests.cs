using System;
using Game.Gameplay;
using NUnit.Framework;
using Entry = Game.Gameplay.DetourAccess.Entrance;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions and approach distances in mm.
    public class B7009Tests
    {
        private static DetourAccess.Result Pick(params Entry[] entries)
        {
            return DetourAccess.Choose(Feature.Pallets, 2500, 4000, 200, 100, entries).Access;
        }

        [Test]
        public void ShortestFittingApproachAndExactClearance()
        {
            var result = DetourAccess.Choose(Feature.Pallets | Feature.LooseBulk, 2500, 4000, 200, 100,
                new[] { new Entry("blocked", 2699, 4100, 1), new Entry("far", 3000, 4500, 9000),
                        new Entry("exact", 2700, 4100, 5000) });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual("exact", result.Access.Selected.Value.Id);
            Assert.AreEqual(5000L, result.Access.Selected.Value.DistanceMm);
            Assert.AreEqual(1, result.Access.Rejected.Count);
            Assert.AreEqual("blocked", result.Access.Rejected[0].Id);
        }

        [Test]
        public void NoPassageReportsBothDeficitsInInputOrder()
        {
            var result = Pick(new Entry("z", 2699, 4200, 2), new Entry("b", 2800, 4099, 1),
                              new Entry("a", 2500, 4000, 0));
            Assert.IsNull(result.Selected);
            var gaps = result.Rejected;
            Assert.AreEqual(3, gaps.Count);
            Assert.AreEqual("z", gaps[0].Id);
            Assert.AreEqual(1L, gaps[0].MissingWidthMm);
            Assert.AreEqual(0L, gaps[0].MissingHeightMm);
            Assert.AreEqual("b", gaps[1].Id);
            Assert.AreEqual(0L, gaps[1].MissingWidthMm);
            Assert.AreEqual(1L, gaps[1].MissingHeightMm);
            Assert.AreEqual("a", gaps[2].Id);
            Assert.AreEqual(200L, gaps[2].MissingWidthMm);
            Assert.AreEqual(100L, gaps[2].MissingHeightMm);
        }

        [Test]
        public void EmptyMeansNoPassage()
        {
            var result = Pick();
            Assert.IsNull(result.Selected);
            Assert.AreEqual(0, result.Rejected.Count);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReordering()
        {
            var entries = new[] { new Entry("a", 2700, 4100, 0), new Entry("Z", 2700, 4100, 0) };
            Assert.AreEqual("Z", Pick(entries).Selected.Value.Id);
            Assert.AreEqual("Z", Pick(entries).Selected.Value.Id);
            Assert.AreEqual("a", entries[0].Id);
            Assert.AreEqual("Z", entries[1].Id);
            Assert.AreEqual("Z", Pick(entries[1], entries[0]).Selected.Value.Id);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var unknown = DetourAccess.Choose(null, 1, 1, 0, 0, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Access);
            var invalid = DetourAccess.Choose((Feature)9, 1, 1, 0, 0, null);
            Assert.AreEqual(Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Access);
            var incompatible = DetourAccess.Choose(Feature.None, 1, 1, 0, 0, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Access);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidEntrance()
        {
            var valid = new Entry("a", 2700, 4100, 0);
            Assert.Throws<ArgumentNullException>(() => Pick(null));
            Assert.Throws<ArgumentException>(() => Pick(default(Entry)));
            Assert.Throws<ArgumentException>(() => Pick(new Entry(" ", 1, 1, 0)));
            Assert.Throws<ArgumentException>(() => Pick(new Entry(" a", 1, 1, 0)));
            Assert.Throws<ArgumentException>(() => Pick(valid, new Entry("a", 1, 1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(new Entry("a", 0, 1, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(new Entry("a", 1, -1, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(new Entry("a", 1, 1, -1)));
        }

        [Test]
        public void DimensionsAndOverflow()
        {
            var entries = new[] { new Entry("max", long.MaxValue, long.MaxValue, long.MaxValue) };
            const Feature p = Feature.Pallets;
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourAccess.Choose(p, 0, 1, 0, 0, entries));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourAccess.Choose(p, 1, -1, 0, 0, entries));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourAccess.Choose(p, 1, 1, -1, 0, entries));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourAccess.Choose(p, 1, 1, 0, -1, entries));
            Assert.Throws<OverflowException>(() => DetourAccess.Choose(p, long.MaxValue, 1, 1, 0, entries));
            Assert.Throws<OverflowException>(() => DetourAccess.Choose(p, 1, long.MaxValue, 0, 1, entries));
            var result = DetourAccess.Choose(p, long.MaxValue, long.MaxValue, 0, 0, entries);
            Assert.AreEqual("max", result.Access.Selected.Value.Id);
        }
    }
}
