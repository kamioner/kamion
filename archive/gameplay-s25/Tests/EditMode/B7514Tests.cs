using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialQuote;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes and PLN rates.
    public class B7514Tests
    {
        [Test]
        public void BestNetGainIsRepeatableAndKeepsInputOrder()
        {
            var empty = new Route(1000, 100);
            var offers = new[]
            {
                new Offer("B", 900, new Route(2000, 200)),
                new Offer("A", 600, new Route(1500, 50))
            };
            var result = Choose(Feature.Pallets | Feature.Refrigeration, empty, 600, offers);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(("A", 350L), result.Quote.Value);
            Assert.AreEqual(result, Choose(Feature.Pallets, empty, 600, offers));
            Assert.AreEqual("B", offers[0].Id);
            Assert.AreEqual("A", offers[1].Id);
        }

        [TestCase(0, 499, 2, 2)]
        [TestCase(0, 500, 2, 1)]
        [TestCase(499, 500, 1, 0)]
        [TestCase(500, 499, 0, 1)]
        [TestCase(0, 1500, 1, 0)]
        public void RoundRoutesIndependentlyAndKeepOnlyPositiveGain(int baseline, int ml,
            int freight, int expected)
        {
            var offer = new Offer("x", freight, new Route(ml, 0));
            var quote = Choose(Feature.Pallets, new Route(baseline, 0), 1, new[] { offer }).Quote.Value;
            Assert.AreEqual((long)expected, quote.GainGr);
            Assert.AreEqual(expected > 0 ? "x" : null, quote.OfferId);
        }

        [Test]
        public void ShorterRouteSavesFuelAndTolls()
        {
            var offer = new Offer("x", 100, new Route(1000, 50));
            var result = Choose(Feature.Pallets, new Route(1500, 100), 600, new[] { offer });
            Assert.AreEqual(("x", 450L), result.Quote.Value);
        }

        [Test]
        public void NoOffersMeansEmptyReturn()
        {
            var quote = Choose(Feature.Pallets, default, 0, Array.Empty<Offer>()).Quote.Value;
            Assert.IsNull(quote.OfferId);
            Assert.AreEqual(0L, quote.GainGr);
        }

        [TestCase("Z", "a")]
        [TestCase("a", "Z")]
        public void TieIsOrdinal(string first, string second)
        {
            var offers = new[] { new Offer(first, 1, default), new Offer(second, 1, default) };
            Assert.AreEqual("Z", Choose(Feature.Pallets, default, 0, offers).Quote.Value.OfferId);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void GatePrecedesValidation(Feature? declared, Verdict expected)
        {
            var result = Choose(declared, default, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Quote.HasValue);
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase("x")]
        public void InvalidIdAfterProfitableOffer(string id)
        {
            var offers = new[] { new Offer("x", 1, default), new Offer(id, 0, default) };
            Assert.Throws<ArgumentException>(() => Choose(Feature.Pallets, default, 1, offers));
        }

        [Test]
        public void RejectMissingListAndNegativeInputs()
        {
            const Feature p = Feature.Pallets;
            var none = Array.Empty<Offer>();
            Assert.Throws<ArgumentNullException>(() => Choose(p, default, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, default, -1, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, new Route(-1, 0), 1, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, default, 1,
                new[] { new Offer("x", 1, new Route(0, -1)) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, default, 1,
                new[] { new Offer("x", -1, default) }));
        }

        [Test]
        public void CheckFuelCostTotalAndProfitOverflow()
        {
            const Feature p = Feature.Pallets;
            var none = Array.Empty<Offer>();
            var large = new Route(long.MaxValue, 0);
            Assert.IsTrue(Choose(p, large, 1000, none).Quote.HasValue);
            Assert.Throws<OverflowException>(() => Choose(p, large, 1001, none));
            Assert.Throws<OverflowException>(() => Choose(p, new Route(1000, long.MaxValue), 1, none));
            Assert.Throws<OverflowException>(() => Choose(p, large, 1000,
                new[] { new Offer("x", 1, default) }));
        }
    }
}
