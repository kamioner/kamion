using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageBottleCredit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: example quantities and deposits in grosz.
    public class B8914Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MixedBatchesAreOrdinalAndRepeatable()
        {
            var batches = new[] { new Batch("a", 5, 125), new Batch("A", 2, 300) };
            var entries = new[] { new Return("a", 1, 1), new Return("A", 1, 1), new Return("a", 2, 0) };
            var before = Settle(Pallets, batches, new Return[0]);
            Assert.AreEqual(1225L, before.Plan.OpenGrosz);
            for (int i = 0; i < 2; i++)
            {
                var result = Settle(Pallets, batches, entries);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Settled, result.Status);
                Assert.AreEqual(675L, result.Plan.RefundGrosz);
                Assert.AreEqual(425L, result.Plan.DeductionGrosz);
                Assert.AreEqual(125L, result.Plan.OpenGrosz);
                Assert.AreEqual(0, result.Plan.RejectedIndices.Count);
            }
            Assert.AreEqual(new Batch("a", 5, 125), batches[0]);
            Assert.AreEqual(new Return("a", 1, 1), entries[0]);
        }

        [Test]
        public void LastEntryExceedsRemainingStockByOne()
        {
            var entries = new[] { new Return("x", 2, 0), new Return("x", 0, 2), new Return("x", 1, 1) };
            var result = Settle(Pallets, new[] { new Batch("x", 5, 100) }, entries);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(1, result.Plan.RejectedIndices.Count);
            Assert.AreEqual(2, result.Plan.RejectedIndices[0]);
            Assert.AreEqual(200L, result.Plan.RefundGrosz);
            Assert.AreEqual(200L, result.Plan.DeductionGrosz);
            Assert.AreEqual(100L, result.Plan.OpenGrosz);
        }

        [Test]
        public void HugeReturnCannotWrapOrConsumeLaterStock()
        {
            var result = Settle(Pallets, new[] { new Batch("x", 1, long.MaxValue) },
                new[] { new Return("x", int.MaxValue, int.MaxValue), new Return("x", 1, 0) });
            Assert.AreEqual(0, result.Plan.RejectedIndices[0]);
            Assert.AreEqual(long.MaxValue, result.Plan.RefundGrosz);
            Assert.AreEqual(0L, result.Plan.OpenGrosz);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Settle(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Plan);
            var missing = Settle(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void InvalidDefinitionsAndOverflowGiveNoPlan()
        {
            var x = new Batch("x", 1, 1);
            var empty = new Return[0];
            Invalid(null, empty);
            Invalid(new[] { x, x }, empty);
            Invalid(new[] { new Batch(" ", 1, 1) }, empty);
            Invalid(new[] { new Batch("x", 0, 1) }, empty);
            Invalid(new[] { new Batch("x", 1, -1) }, empty);
            Invalid(new[] { new Batch("x", 2, long.MaxValue) }, empty);
            Invalid(new[] { x, new Batch("y", 1, long.MaxValue) }, empty);
        }

        [Test]
        public void InvalidEntryDiscardsPartialSettlement()
        {
            var batches = new[] { new Batch("x", 2, 50) };
            Invalid(batches, null);
            Invalid(batches, new[] { new Return("x", 1, 0), new Return("X", 1, 0) });
            Invalid(batches, new[] { new Return(null, 1, 0) });
            Invalid(batches, new[] { new Return("x", -1, 1) });
            Invalid(batches, new[] { new Return("x", 1, -1) });
            Invalid(batches, new[] { new Return("x", 0, 0) });
        }

        static void Invalid(Batch[] batches, Return[] entries)
        {
            var result = Settle(Pallets, batches, entries);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
