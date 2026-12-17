using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotatoWashLine;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic shipment and water inputs.
    public sealed class B3910Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(Pallets, 250, 100, 10, 30, Status.Complete, 2, 50, 30, 0)]
        [TestCase(Pallets, 250, 100, 10, 29, Status.InsufficientWater, 2, 50, 30, 50)]
        [TestCase(Pallets, 250, 100, 10, 10, Status.InsufficientWater, 2, 50, 30, 150)]
        [TestCase(Pallets, 200, 100, 10, 20, Status.Complete, 2, 0, 20, 0)]
        [TestCase(Pallets, 200, 100, 10, 0, Status.InsufficientWater, 2, 0, 20, 200)]
        [TestCase(Pallets, 1, 100, 10, 9, Status.InsufficientWater, 0, 1, 10, 1)]
        [TestCase(Pallets, 0, 100, 10, 0, Status.Complete, 0, 0, 0, 0)]
        [TestCase(Pallets, long.MaxValue, 1, 1, long.MaxValue, Status.Complete, long.MaxValue, 0, long.MaxValue, 0)]
        [TestCase(Pallets, long.MaxValue, long.MaxValue-1, 1, 1, Status.InsufficientWater, 1, 1, 2, 1)]
        [TestCase(Pallets, -1, 1, 1, 0, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(Pallets, 1, 0, 1, 0, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(Pallets, 1, -1, 1, 0, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(Pallets, 1, 1, 0, 0, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(Pallets, 1, 1, -1, 0, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(Pallets, 1, 1, 1, -1, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(Pallets, long.MaxValue, 1, 2, 0, Status.InvalidData, 0, 0, 0, 0)]
        [TestCase(null, -1, 0, 0, -1, Status.Unknown, 0, 0, 0, 0)]
        [TestCase((CargoFit.Feature)128, -1, 0, 0, -1, Status.Unknown, 0, 0, 0, 0)]
        [TestCase(CargoFit.Feature.None, -1, 0, 0, -1, Status.Incompatible, 0, 0, 0, 0)]
        [TestCase(CargoFit.Feature.LooseBulk, -1, 0, 0, -1, Status.Incompatible, 0, 0, 0, 0)]
        public void CalculatesShipment(CargoFit.Feature? declared, long mass, long capacity,
            long perCycle, long available, Status state, long full, long partialKg,
            long required, long unwashed)
        {
            var result = Calculate(declared, mass, capacity, perCycle, available);
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(full, result.FullBatches);
            Assert.AreEqual(partialKg, result.PartialBatchKg);
            Assert.AreEqual(required, result.RequiredLitres);
            Assert.AreEqual(unwashed, result.UnwashedKg);
        }
    }
}
