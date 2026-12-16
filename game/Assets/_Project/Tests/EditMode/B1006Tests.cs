using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1006Tests
    {
        // WORKING_VALUE: synthetic tank levels, request, rates and price list.
        private static QuoteArchive Quote(double current, decimal? rate) =>
            QuoteArchive.Capture(100, current, 30, rate, "v1");

        [TestCase(80, 5, false, false, 0)]
        [TestCase(90, 5, true, false, -50)]
        [TestCase(80, 6, false, true, 20)]
        [TestCase(90, 10, true, true, 0)]
        public void SameVersionComparesComponentsIndependently(int current, int rate,
            bool litresChanged, bool rateChanged, int deltaPln)
        {
            var change = QuoteArchive.Compare(Quote(80, 5m), Quote(current, rate));
            Assert.That(change.HasValue, Is.True);
            Assert.That(change.Value.LitresChanged, Is.EqualTo(litresChanged));
            Assert.That(change.Value.RateChanged, Is.EqualTo(rateChanged));
            Assert.That(change.Value.CostDeltaPln, Is.EqualTo((decimal)deltaPln));
        }

        [Test]
        public void MissingQuotePreventsComparisonOnEitherSide()
        {
            var missing = Quote(80, null);
            var known = Quote(80, 5m);
            Assert.That(QuoteArchive.Compare(missing, known), Is.Null);
            Assert.That(QuoteArchive.Compare(known, missing), Is.Null);
            Assert.That(QuoteArchive.Compare(missing, missing), Is.Null);
        }
    }
}
