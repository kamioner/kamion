using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintBales;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B4014Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, null, 0, -1).Decision);
            Assert.AreEqual(Status.Unknown, Plan((CargoFit.Feature)8, null, 0, -1).Decision);
            Assert.AreEqual(Status.Incompatible, Plan(CargoFit.Feature.None, null, 0, -1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, null, 1, 0).Decision);
        }

        [Test]
        public void PoolsNetBeforeDivisionAndKeepsInput()
        {
            var batches = new[] { new Batch("b", "p", 1800, 200), new Batch("a", "p", 900, 150) };
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, batches, 1000, 2);
            Assert.AreEqual(Status.Fits, result.Decision);
            Assert.AreEqual(2L, result.FullBales);
            Assert.AreEqual(350L, result.RemainderGrams);
            Assert.AreEqual(new Batch("b", "p", 1800, 200), batches[0]);
            Assert.AreEqual(new Batch("a", "p", 900, 150), batches[1]);
            var shortTrip = Plan(Pallets, batches, 1000, 1);
            Assert.AreEqual(Status.InsufficientSlots, shortTrip.Decision);
            Assert.AreEqual(2L, shortTrip.FullBales);
            Assert.AreEqual(350L, shortTrip.RemainderGrams);
        }

        [Test]
        public void OnlyFullBalesNeedSlots()
        {
            Assert.AreEqual(Status.Fits, Plan(Pallets, new Batch[0], 10, 0).Decision);
            var partial = Plan(Pallets, new[] { new Batch("a", "p", 10, 1) }, 10, 0);
            Assert.AreEqual(Status.Fits, partial.Decision);
            Assert.AreEqual(0L, partial.FullBales);
            Assert.AreEqual(9L, partial.RemainderGrams);
        }

        [Test]
        public void NegativeBatchWinsBeforeOverflowInOrdinalOrder()
        {
            var batches = new[] { new Batch("x", "p", long.MaxValue, 0), new Batch("y", "p", 1, 0),
                new Batch("a", "p", 0, 1), new Batch("Z", "q", 5, 6) };
            var result = Plan(Pallets, batches, 1, 0);
            Assert.AreEqual(Status.NegativeNet, result.Decision);
            Assert.AreEqual("Z", result.NegativeBatchId);
        }

        [Test]
        public void ValidatesDefinitionsAndRanges()
        {
            var good = new[] { new Batch("a", "p", 1, 1) };
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, good, 0, 1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, good, -1, 1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, good, 1, -1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { good[0], good[0] }, 1, 1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { new Batch(" ", "p", 1, 0) }, 1, 1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { new Batch("a", "", 1, 0) }, 1, 1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { new Batch("a", "p", -1, 0) }, 1, 1).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { new Batch("a", "p", 1, -1) }, 1, 1).Decision);
        }

        [Test]
        public void ChecksOverflowOnNetOnly()
        {
            var max = new Batch("a", "p", long.MaxValue, 0);
            var exact = Plan(Pallets, new[] { max, new Batch("A", "p", 1, 1) }, 1, long.MaxValue);
            Assert.AreEqual(Status.Fits, exact.Decision);
            Assert.AreEqual(long.MaxValue, exact.FullBales);
            Assert.AreEqual(0L, exact.RemainderGrams);
            var overflow = Plan(Pallets, new[] { max, new Batch("b", "p", 1, 0) }, 1, 0);
            Assert.AreEqual(Status.Overflow, overflow.Decision);
        }
    }
}
