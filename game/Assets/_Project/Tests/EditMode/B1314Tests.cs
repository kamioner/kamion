using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1314Tests
    {
        // WORKING_VALUE: one litre makes the supplied test price equal the trip cost.
        static OfferMargin Margin(decimal payment, decimal? cost) =>
            OfferMargin.Calculate(payment, 100, 0, 1, cost);

        static void Check(OfferMargin[] input, int[] leaders, int[] zero = null, int[] unknown = null)
        {
            var before = (OfferMargin[])input.Clone();
            var result = new OfferReturnRatio(input);
            Assert.That(result.Leaders, Is.EqualTo(leaders));
            Assert.That(result.ZeroCost, Is.EqualTo(zero ?? Array.Empty<int>()));
            Assert.That(result.UnknownCost, Is.EqualTo(unknown ?? Array.Empty<int>()));
            Assert.That(input, Is.EqualTo(before));
        }

        [Test]
        public void TiesKeepOrderAndExcludeZeroAndMissingCosts() =>
            Check(new[] { Margin(100, 50), Margin(60, 30), Margin(10, 0), Margin(4, null) },
                new[] { 0, 1 }, new[] { 2 }, new[] { 3 });

        [Test]
        public void MissingCostsHaveNoLeader() =>
            Check(new[] { Margin(7, null), Margin(5, null) }, Array.Empty<int>(), unknown: new[] { 0, 1 });

        [Test]
        public void EmptyInputHasNoIndices() => Check(Array.Empty<OfferMargin>(), Array.Empty<int>());

        [Test]
        public void SmallestRelativeLossWins() =>
            Check(new[] { Margin(1, 2), Margin(80, 100), Margin(0, 0), Margin(8, 10) },
                new[] { 1, 3 }, new[] { 2 });

        [Test]
        public void FractionalCostsUseRelativeProfit() =>
            Check(new[] { Margin(1.05m, 1), Margin(0.11m, 0.10m) }, new[] { 1 });

        [Test]
        public void LargeCostsPreserveSmallDifferences() =>
            Check(new[] { Margin(decimal.MaxValue - 1, decimal.MaxValue),
                Margin(decimal.MaxValue, decimal.MaxValue) }, new[] { 1 });
    }
}
