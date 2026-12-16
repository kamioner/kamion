using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1208Tests
    {
        // WORKING_VALUE
        [Test]
        public void TiesDoNotDominateAndMissingEstimatesStaySeparate()
        {
            var model = new OfferTradeoff(new[]
            {
                ("A", OfferMargin.Calculate(10, 4, 0, 100, 1)),
                ("B", OfferMargin.Calculate(9, 4, 0, 100, 1)),
                ("C", OfferMargin.Calculate(13, 5, 0, 100, 1)),
                ("D", OfferMargin.Calculate(10, 4, 0, 100, 1)),
                ("E", OfferMargin.Calculate(20, 4, 0, null, 1))
            });

            Assert.That(model.Unpriced, Is.EqualTo(new[] { "E" }));
            var better = model.BetterVariantIds;
            Assert.That(better.Count, Is.EqualTo(4));
            Assert.That(better["A"], Is.Empty);
            Assert.That(better["B"], Is.EqualTo(new[] { "A", "D" }));
            Assert.That(better["C"], Is.Empty);
            Assert.That(better["D"], Is.Empty);
        }

        [Test]
        public void LowerFuelCostWinsEvenAtEqualLossAndKeepsInputOrder()
        {
            var model = new OfferTradeoff(new[]
            {
                ("X", OfferMargin.Calculate(3, 5, 0, 100, 1)),
                ("Z", OfferMargin.Calculate(2, 4, 0, 100, 1)),
                ("Y", OfferMargin.Calculate(2, 3, 0, 100, 1))
            });

            Assert.That(model.Unpriced, Is.Empty);
            Assert.That(model.BetterVariantIds["X"], Is.EqualTo(new[] { "Z", "Y" }));
            Assert.That(model.BetterVariantIds["Z"], Is.EqualTo(new[] { "Y" }));
            Assert.That(model.BetterVariantIds["Y"], Is.Empty);
        }

        [Test]
        public void EmptyInputReturnsEmptyGroups()
        {
            var model = new OfferTradeoff(Array.Empty<(string, OfferMargin)>());
            Assert.That(model.BetterVariantIds.Count, Is.Zero);
            Assert.That(model.Unpriced, Is.Empty);
        }
    }
}
