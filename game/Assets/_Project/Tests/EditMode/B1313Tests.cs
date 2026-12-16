using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1313Tests
    {
        // WORKING_VALUE: synthetic payments, distances, consumption and prices.
        readonly OfferMargin a = OfferMargin.Calculate(100m, 100, 0, 20, 1m);
        readonly OfferMargin b = OfferMargin.Calculate(120m, 100, 0, 50, 1m);

        static void Check(OfferMargin selected, OfferMargin alternative,
            decimal payment, decimal? cost, decimal? result)
        {
            var change = OfferPairChoice.Compare(selected, alternative);
            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.PaymentDeltaPln, Is.EqualTo(payment));
            Assert.That(change.Value.FuelCostDeltaPln, Is.EqualTo(cost));
            Assert.That(change.Value.ResultDeltaPln, Is.EqualTo(result));
        }

        [Test]
        public void ReversingPairReversesDeltasAndPreservesInputs()
        {
            var pair = new[] { a, b };
            Check(pair[0], pair[1], 20m, 30m, -10m);
            Check(pair[1], pair[0], -20m, -30m, 10m);
            Assert.That(pair, Is.EqualTo(new[] { a, b }));
        }

        [Test]
        public void MissingCostLeavesOnlyPayment()
        {
            var unknown = OfferMargin.Calculate(120m, 100, 0, 50, null);
            Check(a, unknown, 20m, null, null);
            Check(unknown, a, -20m, null, null);
            Check(unknown, unknown, 0m, null, null);
        }

        [Test]
        public void EqualResultsKeepDirectionAndGroszPrecision()
        {
            Check(a, OfferMargin.Calculate(100.01m, 100, 0, 20.01, 1m), .01m, .01m, 0m);
        }

        [Test]
        public void EmptyOrIncompletePairHasNoComparison()
        {
            Assert.That(OfferPairChoice.Compare(null, null), Is.Null);
            Assert.That(OfferPairChoice.Compare(a, null), Is.Null);
            Assert.That(OfferPairChoice.Compare(null, b), Is.Null);
        }
    }
}
