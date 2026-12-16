using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1025Tests
    {
        [TestCase("Dyspozytornia")]
        [TestCase("List przewozowy")]
        public void SharedComparisonState(string skin)
        {
            // WORKING_VALUE: synthetic tank levels, requests, rates and version.
            var first = QuoteArchive.Capture(100, 80, 30, 5m, null);
            var same = QuoteArchive.Capture(100, 80, 30, 5m, " ");
            var second = QuoteArchive.Capture(100, 90, 30, 6m, "v1");

            Check(null, null, "Brakuje obu wycen.", null);
            Check(null, first, "Brakuje pierwszej wyceny.", null);
            Check(first, null, "Brakuje drugiej wyceny.", null);
            Check(first, same, string.Empty, (false, false, 0m));
            Check(first, second, string.Empty, (true, true, -40m));
            Check(second, first, string.Empty, (true, true, 40m));

            void Check(QuoteArchive a, QuoteArchive b, string message, (bool, bool, decimal)? expected)
            {
                var state = QuoteAvailability.Evaluate(a, b);
                Assert.That(state.Message, Is.EqualTo(message), skin);
                Assert.That(state.CanCompare, Is.EqualTo(expected.HasValue), skin);
                Assert.That(state.Comparison, Is.EqualTo(expected), skin);
                Assert.That(state.Comparison, Is.EqualTo(QuoteArchive.Compare(a, b)), skin);
            }
        }
    }
}
