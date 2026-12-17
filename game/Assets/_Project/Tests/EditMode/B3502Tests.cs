using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.QuarryCrusherRuns.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B3502Tests
    {
        private const Feature Bulk = Feature.LooseBulk;
        private const long M = long.MaxValue;

        // WORKING_VALUE: scenario masses in whole kg.
        [TestCase(Bulk, 81, 100, 80, 150, Status.InsufficientFeed, 2, 200, 50)]
        [TestCase(Bulk, 81, 100, 80, 200, Status.Ready, 2, 200, 0)]
        [TestCase(Bulk, 160, 100, 80, 250, Status.Ready, 2, 200, 0)]
        [TestCase(Bulk, 1, 100, 80, 0, Status.InsufficientFeed, 1, 100, 100)]
        [TestCase(Bulk, 0, 100, 80, 0, Status.Ready, 0, 0, 0)]
        [TestCase(Bulk, M, 1, 1, M, Status.Ready, M, M, 0)]
        [TestCase(Bulk, M, M, M, M, Status.Ready, 1, M, 0)]
        [TestCase(Bulk, M, 2, 2, M, Status.Overflow, 0, 0, 0)]
        [TestCase(Bulk, -1, 100, 80, 200, Status.InvalidInput, 0, 0, 0)]
        [TestCase(Bulk, 1, 100, 80, -1, Status.InvalidInput, 0, 0, 0)]
        [TestCase(Bulk, 1, 0, 1, 200, Status.InvalidInput, 0, 0, 0)]
        [TestCase(Bulk, 1, -1, 1, 200, Status.InvalidInput, 0, 0, 0)]
        [TestCase(Bulk, 1, 100, 0, 200, Status.InvalidInput, 0, 0, 0)]
        [TestCase(Bulk, 1, 100, -1, 200, Status.InvalidInput, 0, 0, 0)]
        [TestCase(Bulk, 1, 100, 101, 200, Status.InvalidInput, 0, 0, 0)]
        [TestCase(null, 1, 100, 0, 200, Status.Unknown, 0, 0, 0)]
        [TestCase((Feature)8, 1, 100, 80, 200, Status.Unknown, 0, 0, 0)]
        [TestCase(Feature.None, 1, 100, 80, 200, Status.Incompatible, 0, 0, 0)]
        [TestCase(Feature.Pallets, M, 2, 1, 0, Status.Incompatible, 0, 0, 0)]
        public void CalculatesFullRuns(Feature? declared, long target, long feed, long product,
            long stock, Status state, long runs, long required, long missing)
        {
            var result = QuarryCrusherRuns.Calculate(declared, target, feed, product, stock);
            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.Runs, Is.EqualTo(runs));
            Assert.That(result.RequiredFeedKg, Is.EqualTo(required));
            Assert.That(result.MissingFeedKg, Is.EqualTo(missing));
        }
    }
}
