using Game.Gameplay;
using NUnit.Framework;
using Status = Game.Gameplay.PreviewMarginDelta.Status;

namespace Game.Tests.EditMode
{
    public class B1109Tests
    {
        // WORKING_VALUE
        static (string OfferId, string VariantId, OfferMargin Margin) Row(string id, decimal pay, decimal? price = 5m)
            => ("1", id, OfferMargin.Calculate(pay, 100, 0, 20, price));

        [Test]
        public void ReorderingAndRepricingKeepOpeningResults()
        {
            var a = Row("A", 300);
            var rows = new[] { a, Row("B", 300) };
            var first = PreviewMarginDelta.Capture(rows, 0);
            var second = PreviewMarginDelta.Capture(rows, 1);
            rows[0] = Row("B", 350);
            rows[1] = a;

            Assert.AreEqual(200m, first.OpeningResultPln);
            Assert.AreEqual((Status.Compared, (decimal?)(0m)), first.Compare(rows));
            Assert.AreEqual((Status.Compared, (decimal?)(50m)), second.Compare(rows));
            rows[1] = Row("A", 275);
            Assert.AreEqual((Status.Compared, (decimal?)(-25m)), first.Compare(rows));
        }

        [Test]
        public void MissingVariantAndMissingEstimatesHaveDistinctStates()
        {
            var a = Row("A", 300);
            var changed = Row("B", 350);
            var unknown = Row("A", 300, null);
            var first = PreviewMarginDelta.Capture(new[] { a, Row("B", 300) }, 0);
            var unavailable = (Status.VariantUnavailable, (decimal?)null);
            var missing = (Status.MissingEstimate, (decimal?)null);

            Assert.AreEqual(unavailable, first.Compare(new[] { changed }));
            Assert.AreEqual(missing, first.Compare(new[] { changed, unknown }));
            Assert.AreEqual(unavailable, first.Compare(new[] { a, a }));
            Assert.AreEqual(unavailable, first.Compare(new[] { ("2", "A", a.Margin) }));
            var unpriced = PreviewMarginDelta.Capture(new[] { unknown }, 0);
            Assert.AreEqual(missing, unpriced.Compare(new[] { a }));
        }
    }
}
