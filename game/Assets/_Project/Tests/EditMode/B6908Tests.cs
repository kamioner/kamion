using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B6908Tests
    {
        // WORKING_VALUE
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1125L, 250L, 6L, 6L, 4L, 125L)]
        [TestCase(1000L, 250L, 4L, 4L, 4L, 0L)]
        [TestCase(1125L, 250L, 2L, 6L, 2L, 625L)]
        [TestCase(1125L, 250L, 6L, 3L, 3L, 375L)]
        [TestCase(249L, 250L, 1L, 1L, 0L, 249L)]
        [TestCase(250L, 250L, 0L, 1L, 0L, 250L)]
        [TestCase(250L, 250L, 1L, 0L, 0L, 250L)]
        [TestCase(0L, 250L, 1L, 1L, 0L, 0L)]
        [TestCase(long.MaxValue, 2L, long.MaxValue, long.MaxValue, long.MaxValue / 2, 1L)]
        public void FillsWholePackages(long oil, long size, long bottles, long cartons,
            long expected, long remaining)
        {
            var run = FlaxOilFill.Fill("Len", oil, size, bottles, cartons, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Verdict);
            Assert.IsTrue(run.Output.HasValue);
            var result = run.Output.Value;
            Assert.AreEqual("Len", result.BatchId);
            Assert.AreEqual(expected, result.Packages);
            Assert.AreEqual(remaining, result.RemainingMl);
            Assert.AreEqual(expected > 0, result.CanFill);
        }

        [Test]
        public void BlocksUndeclaredAndUnsuitableTransport()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var run = FlaxOilFill.Fill("Len", 250, 250, 1, 1, declared);
                Assert.AreEqual(declared == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible
                    : CargoFit.Verdict.Unknown, run.Verdict);
                Assert.IsFalse(run.Output.HasValue);
            }
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            foreach (string id in new[] { null, "", " ", " Len" })
                Assert.Throws<ArgumentException>(() => FlaxOilFill.Fill(id, 1, 1, 1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilFill.Fill("Len", -1, 1, 1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilFill.Fill("Len", 1, 0, 1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilFill.Fill("Len", 1, -1, 1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilFill.Fill("Len", 1, 1, -1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilFill.Fill("Len", 1, 1, 1, -1, Pallets));
        }

        [Test]
        public void RepeatingBatchReturnsSameResult()
        {
            var features = Pallets | CargoFit.Feature.Refrigeration;
            var first = FlaxOilFill.Fill("Len", 501, 250, 2, 2, features);
            Assert.AreEqual(2L, first.Output.Value.Packages);
            Assert.AreEqual(first, FlaxOilFill.Fill("Len", 501, 250, 2, 2, features));
        }
    }
}
