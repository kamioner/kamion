using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Trace = Game.Gameplay.FoldCrateBatchTrace;
using Batch = Game.Gameplay.FoldCrateBatchTrace.Batch;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B6310Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FifoPreservesEachBatchAcrossCycles()
        {
            var queue = new[] { new Batch("Z", "P", 3), new Batch("A", "P", 9),
                new Batch("a", "P", 1) };
            var plan = Trace.Plan(Pallets | CargoFit.Feature.Refrigeration, queue, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            var cycles = plan.Cycles.ToArray();
            Assert.AreEqual(3, cycles.Length);
            Assert.AreEqual("Z:3,A:2", Parts(cycles[0]));
            Assert.AreEqual("A:5", Parts(cycles[1]));
            Assert.AreEqual("A:2,a:1", Parts(cycles[2]));
            Assert.AreEqual(2L, cycles[2].FreeSlots);
            foreach (var cycle in cycles)
            {
                Assert.AreEqual(5L, cycle.FreeSlots + cycle.Parts.Sum(x => x.Count));
                Assert.AreEqual(true, cycle.Parts.All(x => x.ProgramId == cycle.ProgramId));
            }
            var parts = cycles.SelectMany(x => x.Parts).ToArray();
            Assert.AreEqual(queue.Sum(x => x.Count), parts.Sum(x => x.Count));
            foreach (var batch in queue)
                Assert.AreEqual(batch.Count, parts.Where(x => x.Id == batch.Id).Sum(x => x.Count));
        }

        private static string Parts(Trace.Cycle cycle) =>
            string.Join(",", cycle.Parts.Select(x => x.Id + ":" + x.Count));

        [Test]
        public void ProgramChangeClosesPartialCycleAndNeverReopensIt()
        {
            var queue = new[] { new Batch("A", "P", 2), new Batch("B", "p", 4),
                new Batch("C", "P", 1) };
            var cycles = Trace.Plan(Pallets, queue, 4).Cycles.ToArray();
            Assert.AreEqual(3, cycles.Length);
            Assert.AreEqual("P", cycles[0].ProgramId);
            Assert.AreEqual("p", cycles[1].ProgramId);
            Assert.AreEqual("P", cycles[2].ProgramId);
            Assert.AreEqual(2L, cycles[0].FreeSlots);
            Assert.AreEqual(0L, cycles[1].FreeSlots);
            Assert.AreEqual(3L, cycles[2].FreeSlots);
        }

        [Test]
        public void SnapshotIsRepeatableAndLeavesInputUntouched()
        {
            var queue = new[] { new Batch("Z", "P", 3), new Batch("A", "P", 1) };
            var plan = Trace.Plan(Pallets, queue, 4);
            Assert.AreEqual("Z:3,A:1", Parts(plan.Cycles.Single()));
            Assert.AreEqual("Z", queue[0].Id);
            Assert.AreEqual(3L, queue[0].Count);
            Assert.AreEqual("A", queue[1].Id);
            queue[0] = default;
            Assert.AreEqual("Z:3,A:1", Parts(plan.Cycles.Single()));
        }

        [Test]
        public void EmptyQueueAndLongLimits()
        {
            Assert.AreEqual(0, Trace.Plan(Pallets, Array.Empty<Batch>(), 1).Cycles.Count());
            var queue = new[] { new Batch("A", "P", long.MaxValue) };
            var full = Trace.Plan(Pallets, queue, long.MaxValue).Cycles.Single();
            Assert.AreEqual(0L, full.FreeSlots);
            Assert.AreEqual(long.MaxValue, full.Parts.Single().Count);
            Assert.AreEqual(1L, Trace.Plan(Pallets, queue, 1).Cycles.First().Parts.Single().Count);
        }

        [Test]
        public void MissingUnknownAndIncompatibleHaveNoPlan()
        {
            var queue = new[] { new Batch("A", "P", 1) };
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128, CargoFit.Feature.None })
            {
                var plan = Trace.Plan(feature, queue, 1);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, plan.Status);
                Assert.IsNull(plan.Cycles);
            }
        }

        [Test]
        public void RejectsInvalidDataBeforeEnumeration()
        {
            var valid = new Batch("A", "P", 1);
            Assert.Throws<ArgumentNullException>(() => Trace.Plan(Pallets, null, 1));
            Assert.Throws<ArgumentException>(() => Trace.Plan(Pallets, new[] { default(Batch) }, 1));
            Assert.Throws<ArgumentException>(() => Trace.Plan(Pallets, new[] { new Batch(" ", "P", 1) }, 1));
            Assert.Throws<ArgumentException>(() => Trace.Plan(Pallets, new[] { new Batch("A", "", 1) }, 1));
            Assert.Throws<ArgumentException>(() => Trace.Plan(Pallets, new[] { valid, new Batch("A", "Q", 2) }, 1));
            foreach (long n in new long[] { 0, -1 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Trace.Plan(Pallets, new[] { valid }, n));
                Assert.Throws<ArgumentOutOfRangeException>(() => Trace.Plan(Pallets, new[] { new Batch("B", "P", n) }, 1));
            }
            Assert.Throws<OverflowException>(() => Trace.Plan(Pallets,
                new[] { valid, new Batch("B", "P", long.MaxValue) }, 1));
        }
    }
}
