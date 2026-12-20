using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FoldCrateDryRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample times are simulation minutes.
    public class B6312Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Batch[] Batches = { new Batch("b", 30) };
        private static readonly Wash[] History = { new Wash("w", "b", 10) };
        private static readonly Stop[] None = Array.Empty<Stop>();

        [Test]
        public void ExactThresholdAndHalfOpenEdges()
        {
            var stops = new[] { new Stop("a", 0, 10), new Stop("b", 40, 60) };
            var before = Check(Pallets, 39, Batches, History, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, before.Status);
            Assert.AreEqual(1L, before.Results[0].RemainingMinutes);
            Assert.IsFalse(before.Results[0].Ready);
            Assert.IsTrue(Check(Pallets, 40, Batches, History, stops).Results[0].Ready);
            Assert.AreEqual(0L, Check(Pallets, 70, Batches, History, stops).Results[0].RemainingMinutes);
        }

        [Test]
        public void UnionClipsAtBothEndsAndPreservesInput()
        {
            var stops = new[] { new Stop("c", 30, 60), new Stop("a", 5, 15),
                new Stop("b", 12, 20), new Stop("d", 13, 14), new Stop("e", 20, 22) };
            var first = Check(Pallets, 40, Batches, History, stops).Results[0];
            Assert.AreEqual(22L, first.RemainingMinutes);
            Assert.AreEqual("c", stops[0].Id);
            Array.Reverse(stops);
            Assert.AreEqual(first, Check(Pallets, 40, Batches, History, stops).Results[0]);
        }

        [Test]
        public void LatestCompletedWashResetsClockAndBreaksTiesOrdinally()
        {
            var washes = new[] { new Wash("a", "b", 40), new Wash("Z", "b", 40),
                new Wash("future", "b", 41), History[0] };
            var result = Check(Pallets, 40, Batches, washes, None).Results[0];
            Assert.AreEqual("Z", result.WashId);
            Assert.AreEqual(30L, result.RemainingMinutes);
            Assert.IsFalse(result.Ready);
            Assert.AreEqual(result, Check(Pallets, 40, Batches, washes, None).Results[0]);
        }

        [Test]
        public void MissingHistoryOnlyBlocksItsOwnBatch()
        {
            var batches = new[] { Batches[0], new Batch("Z", 5), new Batch("a", 0) };
            var rows = Check(Pallets, 40, batches, new[] { History[0], new Wash("f", "Z", 41) }, None).Results;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("Z", rows[0].BatchId);
            Assert.IsTrue(rows[0].NoCompletedWash);
            Assert.AreEqual(5L, rows[0].RemainingMinutes);
            Assert.IsFalse(rows[1].Ready);
            Assert.IsTrue(rows[2].Ready);
            Assert.AreEqual("b", batches[0].Id);
        }

        [Test]
        public void ExtremeDurationsDoNotOverflow()
        {
            var batches = new[] { new Batch("b", long.MaxValue) };
            var washes = new[] { new Wash("w", "b", 0) };
            Assert.IsTrue(Check(Pallets, long.MaxValue, batches, washes, None).Results[0].Ready);
            var stops = new[] { new Stop("a", 0, long.MaxValue), new Stop("b", 1, long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Check(Pallets, long.MaxValue, batches, washes, stops).Results[0].RemainingMinutes);
        }

        [Test]
        public void CargoGateReturnsOnlyVerdict()
        {
            var unknown = Check(null, 40, Batches, History, None);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Results);
            var incompatible = Check(CargoFit.Feature.Refrigeration, 40, Batches, History, None);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Results);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 0, null, History, None));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, -1, Batches, History, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, new[] { new Batch(" ", 1) }, History, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, new[] { new Batch("b", -1) }, History, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, new[] { Batches[0], Batches[0] }, History, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, Batches, new[] { History[0], History[0] }, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, Batches, new[] { new Wash("w", "x", 1) }, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, Batches, new[] { new Wash("w", "b", -1) }, None));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, Batches, History, new[] { new Stop("s", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, Batches, History, new[] { new Stop("s", 0, 1), new Stop("s", 1, 2) }));
        }
    }
}
