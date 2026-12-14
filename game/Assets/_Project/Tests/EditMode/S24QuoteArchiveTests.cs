using System.Globalization;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class S24QuoteArchiveTests
    {
        // WORKING_VALUE: all tank levels, requested volumes, prices and versions are synthetic.
        [Test]
        public void PriceAndCultureChange_PreservesOriginalQuoteAndUsesNewPriceForNextQuote()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pl-PL");
                var data = (Version: "v1", Price: 6.51m);
                var original = FuelQuote.Calculate(100, 99.75, 20, data.Price).Value;
                var archived = QuoteArchive.Capture(100, 99.75, 20, data.Price, data.Version);

                data = ("v2", 7.23m);
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                var next = QuoteArchive.Capture(100, 99.75, 20, data.Price, data.Version);

                Assert.That(archived.Result, Is.EqualTo(original));
                Assert.That(archived.HasVersion, Is.True);
                Assert.That(archived.PriceListVersion, Is.EqualTo("v1"));
                Assert.That(archived.Currency, Is.EqualTo("PLN"));
                Assert.That(archived.AddedLitres, Is.EqualTo(0.25m));
                Assert.That(archived.PricePlnPerLitre, Is.EqualTo(6.51m));
                Assert.That(archived.CostPln, Is.EqualTo(1.6275m));
                Assert.That(next.PriceListVersion, Is.EqualTo("v2"));
                Assert.That(next.PricePlnPerLitre, Is.EqualTo(7.23m));
                Assert.That(next.CostPln, Is.EqualTo(1.8075m));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void MissingVersion_IsExplicitAndKeepsQuote(string version)
        {
            var archived = QuoteArchive.Capture(100, 99.75, 20, 6.51m, version);
            Assert.That(archived.HasVersion, Is.False);
            Assert.That(archived.PriceListVersion, Is.Null);
            Assert.That(archived.CostPln, Is.EqualTo(1.6275m));
        }

        [Test]
        public void MissingPrice_CreatesNoArchive()
        {
            Assert.That(QuoteArchive.Capture(100, 99.75, 20, null, "v1"), Is.Null);
        }
    }
}
