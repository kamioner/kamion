using Game.Gameplay;
using NUnit.Framework;
using Batch = Game.Gameplay.BikeEmptyRacks.Batch;
using Status = Game.Gameplay.BikeEmptyRacks.Status;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B3013Tests
    {
        private static void Check(Feature? declared, Batch[] batches, long free,
            Status expected, long? spaces = null, long? shortage = null)
        {
            var result = BikeEmptyRacks.Calculate(declared, batches, free);
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(spaces, result.RequiredSpaces);
            Assert.AreEqual(shortage, result.Shortage);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Check(null, null, -1, Status.Unknown);
            Check(Feature.None, null, -1, Status.Incompatible);
            Check(Feature.Pallets, null, -1, Status.InvalidInput);
        }

        [Test]
        public void PartialStacksOfDistinctGroupsNeedTwoSpaces()
        {
            var batches = new[] { new Batch("A", 1, 4), new Batch("a", 2, 4) };
            Check(Feature.Pallets, batches, 1, Status.NoSolution, 2, 1);
            Check(Feature.Pallets, batches, 2, Status.Success, 2, 0);
        }

        [Test]
        public void MergesBeforeRoundingWithEachGroupsOwnLimit()
        {
            var batches = new[] { new Batch("A", 1, 4), new Batch("B", 5, 2), new Batch("A", 3, 4) };
            Check(Feature.Pallets, batches, 6, Status.Success, 4, 0);
            Check(Feature.Pallets, new[] { new Batch("A", 0, 4) }, 0, Status.Success, 0, 0);
        }

        [Test]
        public void RejectsInvalidDataAndConflictingRules()
        {
            Check(Feature.Pallets, null, 0, Status.InvalidInput);
            Check(Feature.Pallets, new Batch[0], -1, Status.InvalidInput);
            Check(Feature.Pallets, new[] { new Batch(" ", 1, 2) }, 0, Status.InvalidInput);
            Check(Feature.Pallets, new[] { new Batch("A", -1, 2) }, 0, Status.InvalidInput);
            Check(Feature.Pallets, new[] { new Batch("A", 1, 0) }, 0, Status.InvalidInput);
            Check(Feature.Pallets, new[] { new Batch("A", 1, 2), new Batch("A", 1, 3) }, 0, Status.InvalidInput);
        }

        [Test]
        public void HandlesMaximumAndRejectsOverflowInEitherSum()
        {
            var max = new Batch("A", long.MaxValue, 1);
            Check(Feature.Pallets, new[] { max }, 0, Status.NoSolution, long.MaxValue, long.MaxValue);
            Check(Feature.Pallets, new[] { max, new Batch("A", 1, 1) }, 0, Status.InvalidInput);
            Check(Feature.Pallets, new[] { max, new Batch("B", 1, 1) }, 0, Status.InvalidInput);
        }
    }
}
