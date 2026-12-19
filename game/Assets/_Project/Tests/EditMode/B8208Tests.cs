using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryProbeGap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: simulation minutes for game mechanics.
    public class B8208Tests
    {
        private const CargoFit.Feature Ready = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        private static readonly Reading[] Empty = Array.Empty<Reading>();

        [Test]
        public void SharedProbeUsesSeparateWindowsAndKeepsInput()
        {
            var batches = new[] { new Batch("a", "p", 10, 30, 7), new Batch("Z", "p", 14, 33, 11) };
            var readings = new[] { new Reading("p", 9), new Reading("p", 14), new Reading("P", 17),
                new Reading("p", 22), new Reading("p", 30), new Reading("p", 40) };
            var first = Evaluate(Ready, batches, readings);
            var second = Evaluate(Ready, batches, readings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Infeasible, first.Status);
            Assert.AreEqual(2, first.Gaps.Count);
            Assert.AreEqual("Z", first.Gaps[0].BatchId);
            Assert.AreEqual(14, first.Gaps[0].From);
            Assert.IsFalse(first.Gaps[0].Exceeded);
            Assert.AreEqual("a", first.Gaps[1].BatchId);
            Assert.AreEqual(14, first.Gaps[1].From);
            Assert.AreEqual(22, first.Gaps[1].Until);
            Assert.AreEqual(1, first.Gaps[1].ExcessMinutes);
            CollectionAssert.AreEqual(first.Gaps, second.Gaps);
            Assert.AreEqual("a", batches[0].Id);
            Assert.AreEqual("P", readings[2].ProbeId);
        }

        [TestCase(0, 10, 30)]
        [TestCase(1, 10, 30)]
        [TestCase(2, 10, 20)]
        [TestCase(3, 10, 24)]
        [TestCase(4, 16, 30)]
        public void EdgesAndTies(int scenario, int start, int end)
        {
            var sets = new[] { Empty, new[] { new Reading("q", 20) },
                new[] { new Reading("p", 10), new Reading("p", 20), new Reading("p", 20), new Reading("p", 30) },
                new[] { new Reading("p", 24) }, new[] { new Reading("p", 16) } };
            var result = Evaluate(Ready, new[] { new Batch("b", "p", 10, 30, end - start) }, sets[scenario]);
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.AreEqual(start, result.Gaps[0].From);
            Assert.AreEqual(end, result.Gaps[0].Until);
            Assert.IsFalse(result.Gaps[0].Exceeded);
        }

        [Test]
        public void FullRangeWithoutReadings()
        {
            var result = Evaluate(Ready, new[] { new Batch("b", "p", 0, long.MaxValue, 0) }, Empty);
            Assert.AreEqual(long.MaxValue, result.Gaps[0].Minutes);
            Assert.AreEqual(long.MaxValue, result.Gaps[0].ExcessMinutes);
            Assert.IsTrue(result.Gaps[0].Exceeded);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(1, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void EquipmentFirst(int? mask, CargoFit.Verdict expected)
        {
            var result = Evaluate((CargoFit.Feature?)mask, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Gaps);
        }

        [TestCase(null, "p", 0, 1, 0)]
        [TestCase("b", " ", 0, 1, 0)]
        [TestCase("b", "p", -1, 1, 0)]
        [TestCase("b", "p", 1, 1, 0)]
        [TestCase("b", "p", 2, 1, 0)]
        [TestCase("b", "p", 0, 1, -1)]
        public void BadBatch(string id, string probe, int from, int until, int limit)
        {
            Invalid(new[] { new Batch(id, probe, from, until, limit) }, Empty);
        }

        [Test]
        public void RejectsMalformedStreamsAndDuplicateDefinitions()
        {
            var batch = new Batch("b", "p", 1, 20, 2);
            var one = new[] { batch };
            Invalid(null, Empty);
            Invalid(Array.Empty<Batch>(), Empty);
            Invalid(one, null);
            Invalid(new[] { batch, batch }, Empty);
            Invalid(one, new[] { new Reading(null, 2) });
            Invalid(one, new[] { new Reading("p", -1) });
            Invalid(one, new[] { new Reading("p", 10), new Reading("q", 9) });
            Invalid(one, new[] { new Reading("p", 10), new Reading("p", 9) });
        }

        private static void Invalid(Batch[] batches, Reading[] readings)
        {
            var result = Evaluate(Ready, batches, readings);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Gaps);
        }
    }
}
