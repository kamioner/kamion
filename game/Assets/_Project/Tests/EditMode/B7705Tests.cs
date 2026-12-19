using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletScreen;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic sizes in µm and masses in g.
    public sealed class B7705Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void BothLimitsCountAndMassIsConserved()
        {
            var grains = new[]
            {
                new Grain("z", 201, 13), new Grain("A", 100, 3),
                new Grain("a", 200, 7), new Grain("b", 99, 2),
                new Grain("c", 150, 5), new Grain("d", 100, 11)
            };
            var snapshot = (Grain[])grains.Clone();
            var run = Screen(Bulk | CargoFit.Feature.Pallets, 100, 200, grains);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            var result = run.Result.Value;
            Assert.AreEqual(2L, result.UndersizeG);
            Assert.AreEqual(26L, result.AcceptedG);
            Assert.AreEqual(13L, result.OversizeG);
            Assert.AreEqual(41L, result.TotalG);
            Assert.AreEqual(result, Screen(Bulk | CargoFit.Feature.Pallets, 100, 200, grains).Result.Value);
            CollectionAssert.AreEqual(snapshot, grains);
        }

        [Test]
        public void EqualLimitsAcceptExactlyOneSize()
        {
            var grains = new[] { new Grain("a", 9, 1), new Grain("b", 10, 2), new Grain("c", 11, 4) };
            var result = Screen(Bulk, 10, 10, grains).Result.Value;
            Assert.AreEqual(1L, result.UndersizeG);
            Assert.AreEqual(2L, result.AcceptedG);
            Assert.AreEqual(4L, result.OversizeG);
        }

        [Test]
        public void EmptyBatchHasZeroMass()
        {
            Assert.AreEqual(0L, Screen(Bulk, 0, 1, Array.Empty<Grain>()).Result.Value.TotalG);
        }

        [Test]
        public void FitPrecedesBatchValidation()
        {
            var unknown = Screen(null, 2, 1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Result.HasValue);
            var undefined = Screen((CargoFit.Feature)128, 2, 1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, undefined.Status);
            Assert.IsFalse(undefined.Result.HasValue);
            var incompatible = Screen(CargoFit.Feature.None, 2, 1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsFalse(incompatible.Result.HasValue);
        }

        [Test]
        public void InvalidLimitsAndMissingBatchAreErrors()
        {
            var empty = Array.Empty<Grain>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Screen(Bulk, 2, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Screen(Bulk, -1, 1, empty));
            Assert.Throws<ArgumentNullException>(() => Screen(Bulk, 0, 1, null));
        }

        [Test]
        public void RejectsMissingAndDuplicateIds()
        {
            Assert.Throws<ArgumentException>(() => Screen(Bulk, 1, 2, new[] { new Grain(null, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Screen(Bulk, 1, 2, new[] { new Grain(" ", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Screen(Bulk, 1, 2,
                new[] { new Grain("x", 1, 1), new Grain("x", 3, 2) }));
        }

        [Test]
        public void RejectsNonPositiveMeasurements()
        {
            foreach (long value in new long[] { 0, -1 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Screen(Bulk, 1, 2, new[] { new Grain("x", value, 1) }));
                Assert.Throws<ArgumentOutOfRangeException>(() => Screen(Bulk, 1, 2, new[] { new Grain("x", 1, value) }));
            }
        }

        [Test]
        public void ChecksFractionAndCombinedOverflow()
        {
            var full = new Grain("x", long.MaxValue, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Screen(Bulk, 2, long.MaxValue, new[] { full }).Result.Value.TotalG);
            Assert.Throws<OverflowException>(() => Screen(Bulk, 2, 3, new[] { full, new Grain("y", 4, 1) }));
            Assert.Throws<OverflowException>(() => Screen(Bulk, 2, 3, new[] { full, new Grain("y", 1, 1) }));
        }
    }
}
