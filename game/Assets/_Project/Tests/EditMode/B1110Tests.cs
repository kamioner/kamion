using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1110Tests
    {
        // WORKING_VALUE: synthetic tank, quantities and rates.
        static QuoteArchive Quote(double litres, decimal rate) =>
            QuoteArchive.Capture(100, 0, litres, rate, null);

        [Test]
        public void SwappingQuotesReversesEvenASubGroszDifference()
        {
            var a = Quote(10, 6m);
            var b = Quote(10, 6.0001m);
            Check(a, b, QuoteCostDirection.FirstCheaper);
            Check(b, a, QuoteCostDirection.SecondCheaper);
        }

        [Test]
        public void EqualCostsTieDespiteDifferentVolumes()
        {
            Check(Quote(10, 6m), Quote(12, 5m), QuoteCostDirection.Tie);
        }

        [Test]
        public void MissingQuotesKeepAvailabilityMessage()
        {
            var a = Quote(10, 6m);
            Check(null, a, QuoteCostDirection.Unavailable);
            Check(a, null, QuoteCostDirection.Unavailable);
            Check(null, null, QuoteCostDirection.Unavailable);
        }

        static void Check(QuoteArchive first, QuoteArchive second, QuoteCostDirection expected)
        {
            var state = QuoteAvailability.Evaluate(first, second);
            var result = state.GetCostDirection();
            Assert.That(result.Direction, Is.EqualTo(expected));
            Assert.That(result.Message, Is.SameAs(state.Message));
        }
    }
}
