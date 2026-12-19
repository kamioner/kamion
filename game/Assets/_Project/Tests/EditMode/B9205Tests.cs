using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragMatRoll;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional contract, all lengths in mm.
    public class B9205Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void KeepsOrderAndNeverReopensOlderRolls()
        {
            var cuts = new[] { new Cut("Z", 50), new Cut("A", 70), new Cut("a", 20) };
            var original = (Cut[])cuts.Clone();
            var first = Calculate(Pallets, 100, 5, cuts);
            var second = Calculate(Pallets, 100, 5, cuts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Verdict);
            Assert.AreEqual(Outcome.Planned, first.Status);
            Assert.AreEqual(3, first.Plan.RollCount);
            CollectionAssert.AreEqual(new long[] { 40, 20, 70 }, first.Plan.RemainingMm);
            CollectionAssert.AreEqual(first.Plan.RemainingMm, second.Plan.RemainingMm);
            CollectionAssert.AreEqual(original, cuts);
        }

        [Test]
        public void ExactFitKeepsZeroRemainder()
        {
            var result = Calculate(Pallets, 100, 5, new[] { new Cut("A", 30), new Cut("B", 50) });
            CollectionAssert.AreEqual(new long[] { 0 }, result.Plan.RemainingMm);
        }

        [Test]
        public void EmptyOrderUsesNoRolls()
        {
            Assert.AreEqual(0, Calculate(Pallets, 100, 0, new Cut[0]).Plan.RollCount);
        }

        [TestCase(91L, 5L)]
        [TestCase(1L, long.MaxValue)]
        [TestCase(long.MaxValue, 0L)]
        public void OversizeRejectsEntirePlan(long length, long allowance)
        {
            var result = Calculate(Pallets, 100, allowance, new[] { new Cut("A", 1), new Cut("B", length) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void ChecksCargoBeforeInputs(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Calculate(declared, 0, -1, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterOversize()
        {
            var cuts = new[] { new Cut("A", 101), new Cut("A", 1) };
            var duplicate = Calculate(Pallets, 100, 0, cuts);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Plan);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 0, 0, new Cut[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 100, -1, new Cut[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 100, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 100, 0, new[] { new Cut(" ", 1) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 100, 0, new[] { new Cut("A", 0) }).Status);
        }
    }
}
