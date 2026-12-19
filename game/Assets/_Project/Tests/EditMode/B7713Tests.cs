using System;
using Game.Gameplay;
using NUnit.Framework;
using Tier = Game.Gameplay.CulletPremium.Threshold;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loads and rates.
    public class B7713Tests
    {
        private const Feature Bulk = Feature.LooseBulk;

        [Test]
        public void UnsortedInclusiveFloorAndRepeatable()
        {
            var tiers = new[] { new Tier("wide", 90, 900), new Tier("strict", 10, 500),
                                new Tier("middle", 40, 101) };
            var snapshot = (Tier[])tiers.Clone();
            for (int i = 0; i < 2; i++)
            {
                var quote = CulletPremium.Calculate(Bulk | Feature.Pallets, 1_500_000, 40, tiers);
                Assert.AreEqual(Verdict.Compatible, quote.Status);
                Assert.AreEqual("middle", quote.Result.Value.ThresholdId);
                Assert.AreEqual(151L, quote.Result.Value.Grosze);
                CollectionAssert.AreEqual(snapshot, tiers);
            }
            Assert.AreEqual("middle", CulletPremium.Calculate(Bulk, 1, 11, tiers).Result.Value.ThresholdId);
        }

        [Test]
        public void TiesUseOrdinalIdRegardlessOfOrder()
        {
            var a = new Tier("a", 0, 100);
            var z = new Tier("Z", 0, 1);
            foreach (var tiers in new[] { new[] { a, z }, new[] { z, a } })
            {
                var award = CulletPremium.Calculate(Bulk, 1, 0, tiers).Result.Value;
                Assert.AreEqual("Z", award.ThresholdId);
                Assert.AreEqual(0L, award.Grosze);
            }
        }

        [Test]
        public void NoMatchStillHasAResult()
        {
            foreach (var tiers in new[] { Array.Empty<Tier>(), new[] { new Tier("x", 99, 100) } })
            {
                var quote = CulletPremium.Calculate(Bulk, 1_000_000, 100, tiers);
                Assert.AreEqual(Verdict.Compatible, quote.Status);
                Assert.IsNull(quote.Result.Value.ThresholdId);
                Assert.AreEqual(0L, quote.Result.Value.Grosze);
            }
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (Feature? declared in new Feature?[] { null, (Feature)12, Feature.None, Feature.Pallets })
            {
                var quote = CulletPremium.Calculate(declared, -1, -1, null);
                Assert.AreEqual(declared == null || declared == (Feature)12
                    ? Verdict.Unknown : Verdict.Incompatible, quote.Status);
                Assert.IsFalse(quote.Result.HasValue);
            }
        }

        [Test]
        public void InvalidLoad()
        {
            var tiers = Array.Empty<Tier>();
            Assert.Throws<ArgumentNullException>(() => CulletPremium.Calculate(Bulk, 1, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => CulletPremium.Calculate(Bulk, 0, 0, tiers));
            Assert.Throws<ArgumentOutOfRangeException>(() => CulletPremium.Calculate(Bulk, -1, 0, tiers));
            Assert.Throws<ArgumentOutOfRangeException>(() => CulletPremium.Calculate(Bulk, 1, -1, tiers));
            Assert.Throws<ArgumentOutOfRangeException>(() => CulletPremium.Calculate(Bulk, 1, 1_000_001, tiers));
        }

        [Test]
        public void ValidateEvenAfterExactMatch()
        {
            var first = new Tier("x", 10, 1);
            foreach (var id in new[] { null, "", " ", "x" })
                Assert.Throws<ArgumentException>(() =>
                    CulletPremium.Calculate(Bulk, 1, 10, new[] { first, new Tier(id, 1, 0) }));
            foreach (var bad in new[] { new Tier("y", -1, 0), new Tier("y", 1_000_001, 0), new Tier("y", 0, -1) })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    CulletPremium.Calculate(Bulk, 1, 10, new[] { first, bad }));
        }

        [Test]
        public void OnlyFinalOverflowFails()
        {
            var tiers = new[] { new Tier("max", 1_000_000, long.MaxValue) };
            Assert.AreEqual(long.MaxValue,
                CulletPremium.Calculate(Bulk, 1_000_000, 1_000_000, tiers).Result.Value.Grosze);
            Assert.Throws<OverflowException>(() => CulletPremium.Calculate(Bulk, 1_000_001, 0, tiers));
        }
    }
}
