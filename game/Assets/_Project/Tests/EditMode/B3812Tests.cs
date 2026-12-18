using NUnit.Framework;
using Juice = Game.Gameplay.OrchardPressJuice;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic press batches and package sizes.
    public sealed class B3812Tests
    {
        [TestCase(7L, 650L, 1000L, 2L, 4550L, 2L, 2L, 550L)]
        [TestCase(7L, 650L, 1000L, 0L, 4550L, 0L, 4L, 550L)]
        [TestCase(5L, 600L, 750L, 4L, 3000L, 4L, 0L, 0L)]
        [TestCase(5L, 600L, 750L, 2L, 3000L, 2L, 2L, 0L)]
        [TestCase(1L, 749L, 750L, 8L, 749L, 0L, 0L, 749L)]
        [TestCase(1L, 751L, 750L, long.MaxValue, 751L, 1L, 0L, 1L)]
        [TestCase(long.MaxValue, 1L, 1L, 0L, long.MaxValue, 0L, long.MaxValue, 0L)]
        public void SplitsVolume(long kg, long yieldMl, long size, long stock,
            long total, long filled, long missing, long tail)
        {
            var package = new Juice.Package("A", size, stock);
            var result = Juice.Calculate(Feature.Pallets | Feature.Refrigeration, kg, yieldMl, package);
            Assert.AreEqual(Juice.Status.Success, result.State);
            Assert.AreEqual(total, result.TotalMl);
            Assert.AreEqual(filled, result.Filled);
            Assert.AreEqual(missing, result.Missing);
            Assert.AreEqual(tail, result.TailMl);
            Assert.AreEqual(stock, package.Available);
        }

        [TestCase(null, 1L, 1L, 1L, 1L)]
        [TestCase("", 1L, 1L, 1L, 1L)]
        [TestCase(" ", 1L, 1L, 1L, 1L)]
        [TestCase("A", 0L, 1L, 1L, 1L)]
        [TestCase("A", -1L, 1L, 1L, 1L)]
        [TestCase("A", 1L, 0L, 1L, 1L)]
        [TestCase("A", 1L, -1L, 1L, 1L)]
        [TestCase("A", 1L, 1L, 0L, 1L)]
        [TestCase("A", 1L, 1L, -1L, 1L)]
        [TestCase("A", 1L, 1L, 1L, -1L)]
        [TestCase("A", long.MaxValue / 2 + 1, 2L, 1L, 1L)]
        public void RejectsInvalidData(string id, long kg, long yieldMl, long size, long stock)
        {
            var result = Juice.Calculate(Feature.Pallets, kg, yieldMl, new Juice.Package(id, size, stock));
            Assert.AreEqual(Juice.Status.InvalidData, result.State);
        }

        [TestCase(null, Juice.Status.Unknown)]
        [TestCase((Feature)8, Juice.Status.Unknown)]
        [TestCase(Feature.None, Juice.Status.Incompatible)]
        [TestCase(Feature.LooseBulk, Juice.Status.Incompatible)]
        public void ChecksVehicleFirst(Feature? declared, Juice.Status expected)
        {
            var package = new Juice.Package("A", 750, 1);
            var result = Juice.Calculate(declared, 5, 650, package);
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(0L, result.TotalMl);
            Assert.AreEqual(0L, result.Filled);
            Assert.AreEqual(0L, result.Missing);
            Assert.AreEqual(0L, result.TailMl);
            Assert.AreEqual(expected, Juice.Calculate(declared, long.MaxValue, 2, package).State);
        }
    }
}
