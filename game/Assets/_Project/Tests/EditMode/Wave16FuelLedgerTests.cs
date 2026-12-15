using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // All fixture amounts, times and volumes are WORKING_VALUE.
    public class Wave16FuelLedgerTests
    {
        string directory;
        string SettingsPath => Path.Combine(directory, "EconomySettings.json");

        [SetUp]
        public void SetUp() => directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void TearDown() => Directory.Delete(directory, true);

        FuelLedger Open(string price)
        {
            File.WriteAllText(SettingsPath,
                "{\"currency\":\"PLN\",\"fuelPricePerLitre\":\"" + price +
                "\",\"paidDeliveriesForNewOffers\":3,\"companiesPerProfile\":1,\"reportSimulationHour\":0}");
            return new FuelLedger(directory, EconomySettings.Load(SettingsPath));
        }

        [Test]
        public void PackagedDefaultsFollowD102()
        {
            var settings = EconomySettings.Load(SettingsPath);
            Assert.AreEqual("PLN", settings.Currency);
            Assert.Greater(settings.FuelPricePerLitre, 0m);
            Assert.AreEqual(3, settings.PaidDeliveriesForNewOffers);
            Assert.AreEqual(1, settings.CompaniesPerProfile);
            Assert.AreEqual(0, settings.ReportSimulationHour);
        }

        [Test]
        public void RestartPreservesOriginalPriceAndSeparatesTrips()
        {
            var deliveries = new DeliveryLedger(Path.Combine(directory, "deliveries.bin"));
            var trip = deliveries.Accept("a", 10m);
            var other = deliveries.Accept("b", 0m);
            var id = Guid.NewGuid();
            var fuel = Open("5.20");
            fuel.Purchase(id, trip, 86399, 100, 97.5, 50);
            Assert.IsNull(fuel.Read().Profit(DeliveryReceipt.Find(deliveries.Read(), trip)));

            fuel = Open("6.15");
            var first = fuel.Purchase(id, trip, 86400, 100, 100, 50);
            Assert.AreEqual(1, fuel.Read().Costs.Count);
            Assert.AreEqual(id, first.ReceiptId);
            Assert.AreEqual(trip, first.DeliveryId);
            Assert.AreEqual(86399, first.SimulationSeconds);
            Assert.AreEqual(2.5m, first.Litres);
            Assert.AreEqual(5.20m, first.PricePerLitre);
            Assert.AreEqual(13m, first.Cost);
            fuel.Purchase(Guid.NewGuid(), trip, 86401, 100, 50, 2);
            deliveries.ConfirmUnload(trip, 100m);
            var paid = DeliveryReceipt.Find(deliveries.Read(), trip);
            Assert.AreEqual(74.70m, fuel.Read().Profit(paid));
            fuel.Purchase(Guid.NewGuid(), other, 86402, 100, 50, 1);
            var state = Open("7").Read();
            Assert.AreEqual(3, state.Costs.Count);
            Assert.AreEqual(74.70m, state.Profit(paid));
            Assert.AreEqual(78.55m, state.NetBalance(deliveries.Read()));
            Assert.AreEqual(110m, deliveries.Read().Balance);
            Assert.IsEmpty(new FuelLedger(Path.Combine(directory, "other"),
                EconomySettings.Load(SettingsPath)).Read().Costs);
        }

        [TestCase(100, 5)]
        [TestCase(50, -1)]
        [TestCase(50, 0)]
        public void NoFuelNoReceipt(int current, int requested)
        {
            var fuel = Open("5");
            Assert.IsNull(fuel.Purchase(Guid.NewGuid(), Guid.NewGuid(), 0, 100, current, requested));
            Assert.IsEmpty(fuel.Read().Costs);
        }

        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("5,20")]
        public void InvalidPriceCannotReplaceDefaults(string price)
        {
            Assert.Throws<InvalidDataException>(() => Open(price));
        }
    }
}
