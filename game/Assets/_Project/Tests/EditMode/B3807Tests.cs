using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardPressDeadline;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and vehicle declarations.
    public class B3807Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AcrossMidnightKeepsSignedMarginsAndInputOrder()
        {
            var batches = new[] { new Batch("C", 1430, 25), new Batch("B", 1430, 15), new Batch("A", 1440, 10) };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 1450, batches);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(3, result.Margins.Count);
            Assert.AreEqual(5L, result.Margins[0].Minutes);
            Assert.AreEqual(-5L, result.Margins[1].Minutes);
            Assert.AreEqual(0L, result.Margins[2].Minutes);
            Assert.AreEqual(true, result.Margins[2].OnTime);
            Assert.AreEqual("B", result.MostAtRisk.Value.Id);
            Assert.AreEqual(false, result.MostAtRisk.Value.OnTime);
            Assert.AreEqual("C", batches[0].Id);
            Assert.AreEqual("A", batches[2].Id);
        }

        [TestCase("a", "Z")]
        [TestCase("Z", "a")]
        public void EqualMarginsUseOrdinalId(string first, string second)
        {
            var result = Evaluate(Pallets, 0, new[] { new Batch(first, 0, 0), new Batch(second, 0, 0) });
            Assert.AreEqual("Z", result.MostAtRisk.Value.Id);
            Assert.AreEqual(true, result.MostAtRisk.Value.OnTime);
        }

        [Test]
        public void FullMinuteRange()
        {
            var result = Evaluate(Pallets, long.MaxValue, new[] { new Batch("A", 0, 0), new Batch("B", 1, long.MaxValue - 1) });
            Assert.AreEqual(-long.MaxValue, result.MostAtRisk.Value.Minutes);
            Assert.AreEqual(0L, result.Margins[1].Minutes);
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, 0, new[] { new Batch("A", 0, long.MaxValue) }).MostAtRisk.Value.Minutes);
        }

        private static void NoCalculation(Status expected, Result result)
        {
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(0, result.Margins.Count);
            Assert.AreEqual(null, result.MostAtRisk);
        }

        [Test]
        public void VehicleVerdictPrecedesInvalidInput()
        {
            NoCalculation(Status.Unknown, Evaluate(null, -1, null));
            NoCalculation(Status.Unknown, Evaluate((CargoFit.Feature)8 | Pallets, -1, null));
            NoCalculation(Status.Incompatible, Evaluate(CargoFit.Feature.None, -1, null));
            NoCalculation(Status.Incompatible, Evaluate(CargoFit.Feature.LooseBulk, 0, new[] { new Batch("A", 0, 1) }));
        }

        [Test]
        public void EmptyManifestIsDistinctFromInvalidData()
        {
            NoCalculation(Status.NoBatches, Evaluate(Pallets, 0, new Batch[0]));
            NoCalculation(Status.InvalidData, Evaluate(Pallets, 0, null));
            NoCalculation(Status.InvalidData, Evaluate(Pallets, -1, new Batch[0]));
        }

        [TestCase(null, 0L, 1L)]
        [TestCase("", 0L, 1L)]
        [TestCase(" ", 0L, 1L)]
        [TestCase("A", 1L, 2L)]
        [TestCase("B", -1L, 1L)]
        [TestCase("B", 0L, -1L)]
        [TestCase("B", 1451L, 1L)]
        [TestCase("B", 1L, long.MaxValue)]
        public void InvalidSecondBatchDiscardsAllMargins(string id, long harvest, long age)
        {
            NoCalculation(Status.InvalidData, Evaluate(Pallets, 1450,
                new[] { new Batch("A", 0, 1), new Batch(id, harvest, age) }));
        }
    }
}
