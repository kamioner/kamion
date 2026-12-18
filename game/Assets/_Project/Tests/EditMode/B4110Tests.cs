using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.HoneyStack.Status;

namespace Game.Tests
{
    // WORKING_VALUE: sample dimensions in millimetres and packing counts.
    public class B4110Tests
    {
        [TestCase(770, 10, 3, 24L)]
        [TestCase(769, 10, 2, 16L)]
        [TestCase(350, int.MaxValue, 1, 8L)]
        [TestCase(750, 0, 3, 24L)]
        [TestCase(349, 10, 0, 0L)]
        [TestCase(100, 10, 0, 0L)]
        public void CountsOnlyInternalSeparators(int limit, int separator, int layers, long cartons)
        {
            var result = HoneyStack.Calculate(Feature.Pallets | Feature.Refrigeration,
                "A", limit, 150, 200, separator, 8);
            Assert.AreEqual(layers == 0 ? Status.NoSpace : Status.Fits, result.State);
            Assert.AreEqual(layers, result.Layers);
            Assert.AreEqual(cartons, result.Cartons);
        }

        [Test]
        public void CapacityExceedsIntRange()
        {
            const int max = int.MaxValue;
            var result = HoneyStack.Calculate(Feature.Pallets, "A", max, 0, 1, 0, max);
            Assert.AreEqual(Status.Fits, result.State);
            Assert.AreEqual(max, result.Layers);
            Assert.AreEqual((long)max * max, result.Cartons);
        }

        [TestCase(null, 770, 150, 200, 10, 8)]
        [TestCase("", 770, 150, 200, 10, 8)]
        [TestCase(" ", 770, 150, 200, 10, 8)]
        [TestCase("A", 0, 150, 200, 10, 8)]
        [TestCase("A", 770, -1, 200, 10, 8)]
        [TestCase("A", 770, 150, 0, 10, 8)]
        [TestCase("A", 770, 150, 200, -1, 8)]
        [TestCase("A", 770, 150, 200, 10, 0)]
        public void RejectsInvalidDefinition(string id, int limit, int carrier, int carton,
            int separator, int count)
        {
            var result = HoneyStack.Calculate(Feature.Pallets, id, limit, carrier, carton, separator, count);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(0, result.Layers);
            Assert.AreEqual(0L, result.Cartons);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((Feature)9, Status.Unknown)]
        [TestCase(Feature.None, Status.Incompatible)]
        [TestCase(Feature.LooseBulk, Status.Incompatible)]
        public void ChecksVehicleBeforeInvalidData(Feature? declared, Status expected)
        {
            var result = HoneyStack.Calculate(declared, null, 0, -1, 0, -1, 0);
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(0, result.Layers);
            Assert.AreEqual(0L, result.Cartons);
        }
    }
}
