using System;
using System.IO;
using Game.Controls;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tank, prices, opening balance and simulation times.
    public sealed class Wave28B807Tests
    {
        string root;
        string Config => Path.Combine(root, "EconomySettings.json");

        [SetUp]
        public void SetUp() => root = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void TearDown() => Directory.Delete(root, true);

        void SetPrice(string price)
        {
            string field = price == null ? "" : "\"fuelPricePerLitre\":\"" + price + "\",";
            File.WriteAllText(Config, "{" + field +
                "\"currency\":\"PLN\",\"paidDeliveriesForNewOffers\":3,\"companiesPerProfile\":1,\"reportSimulationHour\":0}");
        }

        [TestCase("8.00", 8)]
        [TestCase("6.00", 6)]
        [TestCase(null, 0)]
        public void OneStopAcrossMidnight(string nextPrice, int expectedRate)
        {
            SetPrice("6.00");
            var settings = EconomySettings.Load(Config);
            var store = new CompanyProfile.Store(root, settings);
            var company = store.Create("Próba");
            var trip = company.Ledger.Accept("A", 100m);
            var course = new DeliveryFlow(trip, "A");
            Assert.IsTrue(course.TryApply(trip, 0, DeliveryFlow.Event.Coupled));
            var pump = new FuelStation(Vector3.zero, 1, company.Fuel, company.Ledger);
            var clock = new TripClock(1439);
            double tank = 95;
            FuelLedger.Receipt Fill(double request) => pump.TryRefuel(course, Guid.NewGuid(),
                (long)clock.ElapsedSeconds, Vector3.zero, false, 100, ref tank, request);

            clock.Advance(59);
            var first = Fill(3);
            Assert.AreEqual(98, tank);
            Assert.AreEqual(82m, company.Balance);
            if (nextPrice != "6.00") SetPrice(nextPrice);
            clock.Advance(1);
            var second = Fill(10);
            clock.Advance(86400);
            var report = new DailyStatement(store, clock, settings);
            var history = company.Fuel.Read();
            foreach (var row in history.Costs)
                TestContext.WriteLine(FormattableString.Invariant(
                    $"t={row.SimulationSeconds} s | {row.Litres} L x {row.PricePerLitre} PLN/L = {row.Cost} PLN"));
            TestContext.WriteLine($"D1={report[1].Costs} D2={report[2].Costs} saldo={company.Balance} PLN");

            Assert.AreEqual(3, report.CurrentDay);
            Assert.AreEqual(first.ReceiptId, history.Costs[0].ReceiptId);
            Assert.AreEqual(3m, history.Costs[0].Litres);
            Assert.AreEqual(6m, history.Costs[0].PricePerLitre);
            Assert.AreEqual(18m, report[1].Costs);
            Assert.AreEqual(2m * expectedRate, report[2].Costs);
            Assert.AreEqual(report[1].Costs + report[2].Costs, 100m - company.Balance);
            if (nextPrice == null)
            {
                Assert.IsNull(second);
                Assert.AreEqual(98, tank);
                Assert.AreEqual(1, history.Costs.Count);
                return;
            }

            Assert.AreEqual(100, tank);
            Assert.AreEqual(2, history.Costs.Count);
            Assert.AreNotEqual(first.ReceiptId, second.ReceiptId);
            Assert.AreEqual(second.ReceiptId, history.Costs[1].ReceiptId);
            Assert.AreEqual(2m, history.Costs[1].Litres);
            Assert.AreEqual((decimal)expectedRate, history.Costs[1].PricePerLitre);
        }
    }
}
