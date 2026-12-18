using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarryHopperFlush;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B3510Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void SplitsInFeedOrderWithoutChangingInputs()
        {
            var rows = new[] { ("B", "A", 0L), ("A", "B", 7L) };
            var kg = new long[] { 3, 6, 1 };
            var r = Calculate(Bulk, "A", "B", rows, kg);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.AreEqual(0L, r.RemainingKg);
            Assert.AreEqual(3, r.Portions.Count);
            Assert.AreEqual((3L, 0L), r.Portions[0]);
            Assert.AreEqual((4L, 2L), r.Portions[1]);
            Assert.AreEqual((0L, 1L), r.Portions[2]);
            Assert.AreEqual((3L, 6L, 1L), (kg[0], kg[1], kg[2]));
            Assert.AreEqual(("A", "B", 7L), rows[1]);
        }

        [Test]
        public void ReverseAndDifferentCaseDoNotSupplyMissingData()
        {
            var r = Calculate(Bulk, "A", "B", new[] { ("B", "A", 0L), ("a", "B", 1L) }, new long[] { 3 });
            Assert.AreEqual(Outcome.MissingTransition, r.Status);
            Assert.IsNull(r.RemainingKg);
            Assert.AreEqual(0, r.Portions.Count);
        }

        [Test]
        public void ExplicitZeroReleasesAll()
        {
            var r = Calculate(Bulk, "A", "B", new[] { ("A", "B", 0L) }, new long[] { 3, 6 });
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.AreEqual((0L, 3L), r.Portions[0]);
            Assert.AreEqual((0L, 6L), r.Portions[1]);
        }

        [Test]
        public void ShortBatchPreservesBalance()
        {
            var r = Calculate(Bulk, "A", "B", new[] { ("A", "B", 7L) }, new long[] { 0, 3 });
            Assert.AreEqual(Outcome.InsufficientMass, r.Status);
            Assert.AreEqual(4L, r.RemainingKg);
            Assert.AreEqual((0L, 0L), r.Portions[0]);
            Assert.AreEqual((3L, 0L), r.Portions[1]);
        }

        [Test]
        public void ExactBoundaryWithBatchLargerThanInt64()
        {
            const long max = long.MaxValue;
            var r = Calculate(Bulk, "A", "B", new[] { ("A", "B", max) }, new[] { max, max });
            Assert.AreEqual(Outcome.Complete, r.Status);
            Assert.AreEqual((max, 0L), r.Portions[0]);
            Assert.AreEqual((0L, max), r.Portions[1]);
        }

        [Test]
        public void InvalidInputProducesNoPartialAllocation()
        {
            var rows = new[] { ("A", "B", 1L) };
            var kg = new long[] { 1 };
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, " ", "B", rows, kg).Status);
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, "A", "B", null, kg).Status);
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, "A", "B", rows, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, "A", "B", new[] { rows[0], rows[0] }, kg).Status);
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, "A", "B", new[] { ("A", "", 1L) }, kg).Status);
            Assert.AreEqual(Outcome.InvalidInput, Calculate(Bulk, "A", "B", new[] { ("A", "B", -1L) }, kg).Status);
            var r = Calculate(Bulk, "A", "B", rows, new long[] { 1, -1 });
            Assert.AreEqual(Outcome.InvalidInput, r.Status);
            Assert.AreEqual(0, r.Portions.Count);
            Assert.IsNull(r.RemainingKg);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var r = Calculate(null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, r.Status);
            Assert.IsNull(r.RemainingKg);
            Assert.AreEqual(0, r.Portions.Count);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            var r = Calculate(CargoFit.Feature.None, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, r.Status);
            Assert.IsNull(r.RemainingKg);
            Assert.AreEqual(0, r.Portions.Count);
        }
    }
}
