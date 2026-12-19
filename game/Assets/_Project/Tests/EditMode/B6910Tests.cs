using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public sealed class B6910Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(550, 50000, 8, 2, 0, 550, 26000)]
        [TestCase(549, 50000, 4, 1, 0, 350, 18000)]
        [TestCase(750, 22000, 6, 1, 2, 550, 22000)]
        [TestCase(750, 21999, 5, 1, 1, 550, 20000)]
        [TestCase(350, 12000, 1, 0, 1, 350, 12000)]
        public void Capacity(int height, int gross, int count, int full, int partial, int used, int weight)
        {
            var result = FlaxOilLayers.Calculate(Pallets, 150, 10000, 200, 2000, 4, height, gross);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            var load = result.Load.Value;
            Assert.AreEqual((long)count, load.Cartons);
            Assert.AreEqual(full, load.FullLayers);
            Assert.AreEqual(partial, load.PartialLayerCartons);
            Assert.AreEqual(used, load.HeightMm);
            Assert.AreEqual((long)weight, load.GrossG);
        }

        [TestCase(349, 12000)]
        [TestCase(350, 11999)]
        [TestCase(0, 12000)]
        [TestCase(350, 0)]
        public void NoRoom(int height, int gross)
        {
            var result = FlaxOilLayers.Calculate(Pallets, 150, 10000, 200, 2000, 4, height, gross);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void CargoGate()
        {
            var unknown = FlaxOilLayers.Calculate(null, 150, 10000, 200, 2000, 4, 550, 26000);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Load);
            var refused = FlaxOilLayers.Calculate(CargoFit.Feature.None, 150, 10000, 200, 2000, 4, 550, 26000);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refused.Verdict);
            Assert.IsNull(refused.Load);
        }

        [TestCase(0, 1, 1, 1, 1, 2, 2)]
        [TestCase(1, -1, 1, 1, 1, 2, 2)]
        [TestCase(1, 1, 0, 1, 1, 2, 2)]
        [TestCase(1, 1, 1, 0, 1, 2, 2)]
        [TestCase(1, 1, 1, 1, 0, 2, 2)]
        [TestCase(1, 1, 1, 1, 1, -1, 2)]
        [TestCase(1, 1, 1, 1, 1, 2, -1)]
        public void Invalid(int pallet, int tare, int carton, int mass, int perLayer, int height, int gross)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FlaxOilLayers.Calculate(Pallets, pallet, tare, carton, mass, perLayer, height, gross));
        }

        [Test]
        public void WideProductAndRepeatability()
        {
            const int max = int.MaxValue;
            var first = FlaxOilLayers.Calculate(Pallets, 1, 0, 1, 2, max, max, long.MaxValue);
            var second = FlaxOilLayers.Calculate(Pallets, 1, 0, 1, 2, max, max, long.MaxValue);
            Assert.AreEqual((max - 1L) * max, first.Load.Value.Cartons);
            Assert.AreEqual(max, first.Load.Value.HeightMm);
            Assert.AreEqual(first, second);
        }
    }
}
