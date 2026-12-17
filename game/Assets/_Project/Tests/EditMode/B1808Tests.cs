using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using O = Game.Gameplay.BulkBucketPlan.Outcome;

namespace Game.Tests.EditMode
{
    public class B1808Tests
    {
        // WORKING_VALUE
        [TestCase(null, 100, 150, 400, 300, O.Unknown, 0, 0)]
        [TestCase(F.None, 100, 150, 400, 300, O.Incompatible, 0, 0)]
        [TestCase(F.LooseBulk, 100, 150, 400, 300, O.Available, 2, 3)]
        [TestCase(F.LooseBulk, 100, 201, 299, 400, O.NoOption, 0, 0)]
        [TestCase(F.LooseBulk, 0, 150, 400, 300, O.InvalidInput, 0, 0)]
        [TestCase(F.LooseBulk, 100, 300, 300, 300, O.Available, 3, 3)]
        [TestCase((F)12, 0, 1, 2, 3, O.Unknown, 0, 0)]
        [TestCase(F.None, 0, 1, 2, 3, O.Incompatible, 0, 0)]
        [TestCase(F.LooseBulk | F.Pallets, 100, 0, 299, 400, O.Available, 1, 2)]
        [TestCase(F.LooseBulk, 100, 300, 400, 299, O.NoOption, 0, 0)]
        [TestCase(F.LooseBulk, 100, 0, 400, 0, O.NoOption, 0, 0)]
        [TestCase(F.LooseBulk, -1, 0, 1, 1, O.InvalidInput, 0, 0)]
        [TestCase(F.LooseBulk, 1, -1, 1, 1, O.InvalidInput, 0, 0)]
        [TestCase(F.LooseBulk, 1, 2, 1, 1, O.InvalidInput, 0, 0)]
        [TestCase(F.LooseBulk, 1, 0, 1, -1, O.InvalidInput, 0, 0)]
        [TestCase(F.LooseBulk, 1, long.MaxValue, long.MaxValue, long.MaxValue, O.Available, long.MaxValue, long.MaxValue)]
        [TestCase(F.LooseBulk, 2, long.MaxValue, long.MaxValue, long.MaxValue, O.NoOption, 0, 0)]
        public void CalculatesInclusiveRange(F? declared, long bucket, long min, long max,
            long free, O status, long first, long last)
        {
            var result = BulkBucketPlan.Calculate(declared, bucket, min, max, free);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(first, result.MinBuckets);
            Assert.AreEqual(last, result.MaxBuckets);
        }
    }
}
