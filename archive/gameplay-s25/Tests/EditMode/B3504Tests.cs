using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.GritBucketCount.Status;

namespace Game.Tests.EditMode
{
    public class B3504Tests
    {
        // WORKING_VALUE. The first case falls one litre short of a third bucket.
        [TestCase(Feature.LooseBulk, "Z1", 299, 900, 750, 100, 150, Status.Success, 2, 99, 600, 450)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 301, 750, 100, 150, Status.Success, 2, 300, 1, 450)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, 449, 100, 150, Status.Success, 2, 300, 600, 149)]
        [TestCase(Feature.LooseBulk | Feature.Pallets, "Z1", 300, 450, 450, 100, 150, Status.Success, 3, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", long.MaxValue, long.MaxValue, long.MaxValue, 1, 1, Status.Success, long.MaxValue, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 99, 900, 750, 100, 150, Status.NoSolution, 0, 99, 900, 750)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 149, 750, 100, 150, Status.NoSolution, 0, 500, 149, 750)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, 0, 100, 150, Status.NoSolution, 0, 500, 900, 0)]
        [TestCase(Feature.LooseBulk, "Z1", -1, 900, 750, 100, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 500, -1, 750, 100, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, -1, 100, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, 750, -1, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, 750, 0, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, 750, 100, -1, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "Z1", 500, 900, 750, 100, 0, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, null, 500, 900, 750, 100, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "", 500, 900, 750, 100, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(Feature.LooseBulk, "  ", 500, 900, 750, 100, 150, Status.InvalidInput, 0, 0, 0, 0)]
        [TestCase(null, "Z1", 500, 900, 750, 0, 0, Status.Unknown, 0, 0, 0, 0)]
        [TestCase((Feature)8, "Z1", 500, 900, 750, 0, 0, Status.Unknown, 0, 0, 0, 0)]
        [TestCase(Feature.None, "Z1", 500, 900, 750, 0, 0, Status.Incompatible, 0, 0, 0, 0)]
        public void CalculatesFullBucketsAndUnusedLimits(Feature? declared, string orderId,
            long litres, long payload, long order, long bucketLitres, long bucketKg,
            Status outcome, long count, long unusedLitres, long unusedPayload, long remainingOrder)
        {
            var result = GritBucketCount.Calculate(declared, orderId, litres, payload, order, bucketLitres, bucketKg);
            Assert.That(result.Outcome, Is.EqualTo(outcome));
            Assert.That(result.Count, Is.EqualTo(count));
            Assert.That(result.UnusedLitres, Is.EqualTo(unusedLitres));
            Assert.That(result.UnusedPayloadKg, Is.EqualTo(unusedPayload));
            Assert.That(result.RemainingOrderKg, Is.EqualTo(remainingOrder));
        }
    }
}
