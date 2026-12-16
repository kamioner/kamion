using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1023Tests
    {
        // WORKING_VALUE
        static (string OfferId, string VariantId, OfferMargin Margin) Row(string offer, string variant, decimal payment)
            => (offer, variant, OfferMargin.Calculate(payment, 100, 0, 20, 5m));

        [TestCase(true, TestName = "B1023_Dyspozytornia")]
        [TestCase(false, TestName = "B1023_ListPrzewozowy")]
        public void ReturnToUniqueVariant(bool dispatch)
        {
            var a = Row("1", "A", 300);
            var b = Row("1", "B", 300);
            var other = Row("2", "B", 300);
            var before = dispatch ? new[] { a, b, other } : new[] { b, a, other };
            Assert.AreEqual(a.Margin.ResultPln, b.Margin.ResultPln);
            var key = OfferPreviewReturn.Capture(before, dispatch ? 1 : 0);

            a = Row("1", "A", 310);
            b = Row("1", "B", 350);
            var after = dispatch ? new[] { b, a, other } : new[] { a, b, other };
            Assert.AreEqual(dispatch ? 0 : 1, key.FindIndex(after));
            Assert.AreEqual(-1, key.FindIndex(new[] { a, other }));
            Assert.AreEqual(-1, key.FindIndex(new[] { b, other, b }));
            Assert.AreEqual(-1, OfferPreviewReturn.Capture(new[] { b, b }, 0).FindIndex(after));
            Assert.AreEqual(-1, OfferPreviewReturn.Capture(before, -1).FindIndex(after));
            var blank = new[] { Row("1", " ", 300) };
            Assert.AreEqual(-1, OfferPreviewReturn.Capture(blank, 0).FindIndex(blank));
        }
    }
}
