using System;
using Game.Gameplay;
using NUnit.Framework;
using Cover = Game.Gameplay.SeedlingShade.Cover;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B5810Tests
    {
        [TestCase(4, false)]
        [TestCase(3, true)]
        public void SeparateGapsAcrossMidnight(int limit, bool exceeded)
        {
            var result = SeedlingShade.Evaluate(Feature.Pallets | Feature.LooseBulk,
                1435, 1445, limit, new[] { new Cover("a", 1439, 1441) });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(4, result.Result.Value.LongestMinutes);
            Assert.AreEqual(8, result.Result.Value.TotalMinutes);
            Assert.AreEqual(exceeded, result.Result.Value.LimitExceeded);
        }

        [Test]
        public void ClipsMergesAndPreservesInput()
        {
            var covers = new[] {
                new Cover("z", 25, 50), new Cover("a", 0, 14),
                new Cover("A", 12, 16), new Cover("b", 14, 15),
                new Cover("c", 16, 18), new Cover("d", 25, 26),
                new Cover("e", 0, 10), new Cover("f", 40, 42)
            };
            var original = (Cover[])covers.Clone();
            for (int i = 0; i < 2; i++)
            {
                var value = SeedlingShade.Evaluate(Feature.Pallets, 10, 40, 6, covers).Result.Value;
                Assert.AreEqual(7, value.LongestMinutes);
                Assert.AreEqual(7, value.TotalMinutes);
                Assert.IsTrue(value.LimitExceeded);
                CollectionAssert.AreEqual(original, covers);
            }
        }

        [Test]
        public void FullCoverAllowsZeroLimit()
        {
            var value = SeedlingShade.Evaluate(Feature.Pallets, 10, 20, 0,
                new[] { new Cover("a", 10, 20) }).Result.Value;
            Assert.AreEqual(0, value.TotalMinutes);
            Assert.AreEqual(0, value.LongestMinutes);
            Assert.IsFalse(value.LimitExceeded);
        }

        [Test]
        public void EmptyCoverAtMaximumDuration()
        {
            var value = SeedlingShade.Evaluate(Feature.Pallets, 0, long.MaxValue,
                long.MaxValue, Array.Empty<Cover>()).Result.Value;
            Assert.AreEqual(long.MaxValue, value.TotalMinutes);
            Assert.AreEqual(long.MaxValue, value.LongestMinutes);
            Assert.IsFalse(value.LimitExceeded);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase(8, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        [TestCase(2, Verdict.Incompatible)]
        public void ChecksPalletsFirst(int? flags, Verdict expected)
        {
            var result = SeedlingShade.Evaluate((Feature?)flags, -1, 0, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Result.HasValue);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenOutsideTrip()
        {
            void Check(params Cover[] covers) => SeedlingShade.Evaluate(Feature.Pallets, 10, 20, 1, covers);
            Assert.Throws<ArgumentNullException>(() => Check(null));
            Assert.Throws<ArgumentException>(() => Check(new Cover(null, 1, 2)));
            Assert.Throws<ArgumentException>(() => Check(new Cover(" ", 1, 2)));
            Assert.Throws<ArgumentException>(() => Check(new Cover("a", 1, 2), new Cover("a", 3, 4)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Cover("a", -1, 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Cover("a", 2, 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Cover("a", 3, 2)));
        }

        [TestCase(-1, 2, 0)]
        [TestCase(2, 2, 0)]
        [TestCase(3, 2, 0)]
        [TestCase(1, 2, -1)]
        public void RejectsInvalidTripOrLimit(int start, int end, int limit)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SeedlingShade.Evaluate(Feature.Pallets, start, end, limit, Array.Empty<Cover>()));
        }
    }
}
