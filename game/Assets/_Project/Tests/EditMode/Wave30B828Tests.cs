using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave30B828Tests
    {
        // WORKING_VALUE: synthetic route, consumption, payment, tank, time and prices.
        [Test]
        public void PriceChange_RepricesSameOfferButPreservesQuoteAndStoredReceipt()
        {
            string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                EconomySettings LoadPrice(string price)
                {
                    string path = Path.Combine(root, "EconomySettings.json");
                    File.WriteAllText(path, "{\"fuelPricePerLitre\":\"" + price +
                        "\",\"currency\":\"PLN\",\"paidDeliveriesForNewOffers\":3,\"companiesPerProfile\":1,\"reportSimulationHour\":0}");
                    return EconomySettings.Load(path);
                }

                OfferMargin Estimate(decimal price) => OfferMargin.Calculate(500m, 80, 20, 30, price);
                var first = LoadPrice("6.51");
                var before = Estimate(first.FuelPricePerLitre);
                var archive = QuoteArchive.Capture(30, 0, 30, first.FuelPricePerLitre, "v1");
                var receipt = new FuelLedger(root, first).Purchase(Guid.NewGuid(), Guid.NewGuid(), 60, 30, 0, 30);
                Assert.AreEqual(195.30m, receipt.Cost);
                Assert.AreEqual(receipt.Cost, archive.CostPln);
                Assert.AreEqual(receipt.Cost, before.FuelCostPln);

                var next = LoadPrice("7.23");
                var after = Estimate(next.FuelPricePerLitre);
                var history = new FuelLedger(root, next).Read();
                Assert.AreEqual(1, history.Costs.Count);
                var saved = history.Costs[0];
                Assert.AreEqual(receipt.ReceiptId, saved.ReceiptId);
                Assert.AreEqual(30m, saved.Litres);
                Assert.AreEqual(6.51m, saved.PricePerLitre);
                Assert.AreEqual(195.30m, saved.Cost);
                Assert.AreEqual("PLN", archive.Currency);
                Assert.AreEqual(saved.Litres, archive.AddedLitres);
                Assert.AreEqual(saved.PricePerLitre, archive.PricePlnPerLitre);
                Assert.AreEqual(saved.Cost, archive.CostPln);
                Assert.AreEqual(500m - archive.CostPln, before.ResultPln);
                Assert.AreEqual(7.23m, next.FuelPricePerLitre);
                Assert.AreEqual(500m, after.PaymentPln);
                Assert.AreEqual(216.90m, after.FuelCostPln);
                decimal expectedGrosze = saved.Litres * (next.FuelPricePerLitre - saved.PricePerLitre) * 100m;
                Assert.AreEqual(expectedGrosze, (before.ResultPln - after.ResultPln) * 100m);
                TestContext.WriteLine(FormattableString.Invariant(
                    $"B-828 WORKING_VALUE 500 PLN 80+20 km 30 L/100 km | {saved.PricePerLitre}->{next.FuelPricePerLitre} PLN/L | {before.ResultPln}->{after.ResultPln} PLN | -{expectedGrosze} gr | archive={archive.CostPln} receipt={saved.Cost} PLN"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }
    }
}
