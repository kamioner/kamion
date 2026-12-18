using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.HoneySample;

namespace Game.Tests
{
    // WORKING_VALUE: simulation minutes and net grams.
    public class B4106Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Batch[] One = { new Batch("A", 10) };

        [Test]
        public void LatestPerBatchIncludesDepartureAndPreservesInputs()
        {
            var batches = new[] { new Batch("B", 20), new Batch("A", 10), new Batch("a", 30) };
            var samples = new[]
            {
                new Sample("A", 5, Decision.Release), new Sample("B", 5, Decision.Hold),
                new Sample("A", 2, Decision.Hold), new Sample("a", 6, Decision.Release),
                new Sample("A", 5, Decision.Release), new Sample("B", 6, Decision.Release)
            };
            var originalBatches = batches.Clone();
            var originalSamples = samples.Clone();
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 5, batches, samples);
            Assert.AreEqual(Status.Released, result.Status);
            Assert.AreEqual(10L, result.ReleasedGrams);
            Assert.AreEqual(20L, result.HeldGrams);
            Assert.AreEqual(30L, result.PendingGrams);
            Assert.AreEqual(originalBatches, batches);
            Assert.AreEqual(originalSamples, samples);
        }

        [Test]
        public void FutureConflictOnlyMattersOnceAvailable()
        {
            var samples = new[] { new Sample("A", 1, Decision.Release), new Sample("A", 1, Decision.Hold) };
            var before = Evaluate(Pallets, 0, One, samples);
            Assert.AreEqual(Status.NoRelease, before.Status);
            Assert.AreEqual(10L, before.PendingGrams);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, One, samples).Status);
        }

        [Test]
        public void SupersededConflictIsStillInvalid()
        {
            var samples = new[] { new Sample("A", 2, Decision.Release),
                new Sample("A", 0, Decision.Hold), new Sample("A", 0, Decision.Release) };
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 2, One, samples).Status);
        }

        [Test]
        public void LaterHoldRevokesRelease()
        {
            var samples = new[] { new Sample("A", 0, Decision.Release), new Sample("A", 1, Decision.Hold) };
            var result = Evaluate(Pallets, 1, One, samples);
            Assert.AreEqual(Status.NoRelease, result.Status);
            Assert.AreEqual(10L, result.HeldGrams);
            Assert.AreEqual(0L, result.ReleasedGrams);
            Assert.AreEqual(0L, result.PendingGrams);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Evaluate(null, -1, null, null).Status);
            Assert.AreEqual(Status.Unknown, Evaluate((CargoFit.Feature)8, -1, null, null).Status);
            Assert.AreEqual(Status.Incompatible, Evaluate(CargoFit.Feature.None, -1, null, null).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, -1, One, new Sample[0]).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 0, null, new Sample[0]).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 0, One, null).Status);
        }

        [Test]
        public void BatchDefinitionsMustBeUniqueAndPositive()
        {
            Status Check(params Batch[] batches) => Evaluate(Pallets, 0, batches, new Sample[0]).Status;
            Assert.AreEqual(Status.InvalidData, Check(One[0], One[0]));
            Assert.AreEqual(Status.InvalidData, Check(new Batch(" ", 1)));
            Assert.AreEqual(Status.InvalidData, Check(new Batch("A", 0)));
            Assert.AreEqual(Status.InvalidData, Check(new Batch("A", -1)));
            Assert.AreEqual(Status.NoRelease, Check());
        }

        [Test]
        public void InvalidSampleData()
        {
            Status Check(Sample sample) => Evaluate(Pallets, 0, One, new[] { sample }).Status;
            Assert.AreEqual(Status.InvalidData, Check(new Sample(null, 0, Decision.Release)));
            Assert.AreEqual(Status.InvalidData, Check(new Sample("", 0, Decision.Hold)));
            Assert.AreEqual(Status.InvalidData, Check(new Sample("B", 0, Decision.Hold)));
            Assert.AreEqual(Status.InvalidData, Check(new Sample("A", -1, Decision.Hold)));
            Assert.AreEqual(Status.InvalidData, Check(new Sample("A", 0, (Decision)99)));
        }

        [Test]
        public void TotalMustFitEvenAcrossCategories()
        {
            var max = new Batch("A", long.MaxValue);
            var samples = new[] { new Sample("A", long.MaxValue, Decision.Release) };
            var exact = Evaluate(Pallets, long.MaxValue, new[] { max }, samples);
            Assert.AreEqual(long.MaxValue, exact.ReleasedGrams);
            var overflow = Evaluate(Pallets, long.MaxValue, new[] { max, new Batch("B", 1) }, samples);
            Assert.AreEqual(Status.InvalidData, overflow.Status);
            Assert.AreEqual(0L, overflow.ReleasedGrams);
        }
    }
}
