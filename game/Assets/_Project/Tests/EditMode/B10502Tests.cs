using System;
using Game.Gameplay;
using NUnit.Framework;
using Stock = Game.Gameplay.JudoJudogiPairs.Stock;
using static Game.Gameplay.JudoJudogiPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament inventory.
    public class B10502Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AggregatesBatchesAndKeepsSizesSeparate()
        {
            var input = new[] {
                new Stock("M", "white", 2, 1),
                new Stock("L", "white", 1, 2),
                new Stock("M", "blue", 2, 2),
                new Stock("M", "white", 1, 1)
            };
            var outcome = Match(Pallets, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
            Assert.AreEqual(5L, outcome.Value.TotalPairs);
            Assert.AreEqual(3, outcome.Value.Groups.Count);
            Assert.AreEqual((new Stock("L", "white", 0, 1), 1L), outcome.Value.Groups[0]);
            Assert.AreEqual((new Stock("M", "blue", 0, 0), 2L), outcome.Value.Groups[1]);
            Assert.AreEqual((new Stock("M", "white", 1, 0), 2L), outcome.Value.Groups[2]);
        }

        [Test]
        public void SameSizeDifferentColorsCannotPair()
        {
            var result = Match(Pallets, new[] {
                new Stock("M", "white", 1, 0), new Stock("M", "blue", 0, 1)
            }).Value;
            Assert.AreEqual(0L, result.TotalPairs);
            Assert.AreEqual(2, result.Groups.Count);
            Assert.AreEqual((new Stock("M", "blue", 0, 1), 0L), result.Groups[0]);
            Assert.AreEqual((new Stock("M", "white", 1, 0), 0L), result.Groups[1]);
        }

        [Test]
        public void ChecksFitBeforeReadingStock()
        {
            var unknown = Match(null, null);
            var incompatible = Match(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Value);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Stock(null, "blue", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Stock("M", " ", 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { new Stock("M", "blue", -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, new[] { new Stock("M", "blue", 0, -1) }));
        }

        [Test]
        public void ChecksBatchAndTotalOverflow()
        {
            var full = new Stock("M", "blue", long.MaxValue, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Match(Pallets, new[] { full }).Value.TotalPairs);
            Assert.Throws<OverflowException>(() => Match(Pallets, new[] { full, new Stock("M", "blue", 0, 1) }));
            Assert.Throws<OverflowException>(() => Match(Pallets, new[] { full, new Stock("L", "blue", 1, 1) }));
        }

        [Test]
        public void RepeatableOrdinalOrderPreservesInput()
        {
            var input = new[] { new Stock("a", "white", 2, 1), new Stock("Z", "white", 0, 1) };
            var copy = (Stock[])input.Clone();
            var first = Match(Pallets, input).Value;
            var second = Match(Pallets, input).Value;
            Assert.AreEqual("Z", first.Groups[0].Remaining.SizeId);
            Assert.AreEqual(first.TotalPairs, second.TotalPairs);
            CollectionAssert.AreEqual(first.Groups, second.Groups);
            CollectionAssert.AreEqual(copy, input);
        }
    }
}
