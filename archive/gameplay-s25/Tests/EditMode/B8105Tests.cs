using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardBranchOverlap;

namespace Game.Tests
{
    // All example dimensions are WORKING_VALUE, in mm.
    public sealed class B8105Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReachesPastNeighbourAndContainsItsCrown()
        {
            var row = new[] { new Crown("A", 0, 100), new Crown("B", 20, 40), new Crown("C", 80, 120) };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, row);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Pairs.Count);
            AssertPair(result.Pairs[0], "A", "B", 20);
            AssertPair(result.Pairs[1], "A", "C", 20);
        }

        static void AssertPair(Pair pair, string first, string second, long length)
        {
            Assert.AreEqual(first, pair.FirstId);
            Assert.AreEqual(second, pair.SecondId);
            Assert.AreEqual(length, pair.LengthMm);
        }

        [Test]
        public void TouchAndGapAreClear()
        {
            Assert.IsEmpty(Check(Pallets, new[] {
                new Crown("A", 0, 10), new Crown("B", 10, 20), new Crown("C", 21, 22)
            }).Pairs);
            Assert.IsEmpty(Check(Pallets, Array.Empty<Crown>()).Pairs);
        }

        [Test]
        public void OrdinalTiesAndExtremeEndpointsAreRepeatable()
        {
            var row = new[] { new Crown("X", long.MaxValue - 1, long.MaxValue),
                new Crown("a", 0, long.MaxValue), new Crown("A", 0, long.MaxValue) };
            var copy = (Crown[])row.Clone();
            for (int run = 0; run < 2; run++)
            {
                var pairs = Check(Pallets, row).Pairs;
                Assert.AreEqual(3, pairs.Count);
                AssertPair(pairs[0], "A", "a", long.MaxValue);
                AssertPair(pairs[1], "A", "X", 1);
                AssertPair(pairs[2], "a", "X", 1);
                CollectionAssert.AreEqual(copy, row);
            }
        }

        [Test]
        public void GatePrecedesRowValidation()
        {
            var unknown = Check(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Pairs);
            var unsupported = Check(Pallets | (CargoFit.Feature)8, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Pairs);
            var blocked = Check(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Pairs);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { default(Crown) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Crown(" ", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] {
                new Crown("A", 0, 1), new Crown("A", 2, 3)
            }));
        }

        [TestCase(long.MinValue, long.MaxValue)]
        [TestCase(1L, 1L)]
        [TestCase(2L, 1L)]
        public void RejectsInvalidRange(long start, long end)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Check(Pallets, new[] { new Crown("A", start, end) }));
        }
    }
}
