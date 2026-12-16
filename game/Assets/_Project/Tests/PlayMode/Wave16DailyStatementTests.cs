using System;
using System.IO;
using Game.Controls;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic times, amounts and tank parameters.
    public sealed class Wave16DailyStatementTests
    {
        [Test]
        public void TripClockResumesFractionAcrossMidnight()
        {
            var clock = new TripClock(23 * 60 + 59);
            Assert.AreEqual(1439, clock.Minutes);
            clock.Advance(15.125);
            clock.Advance(3600, paused: true);
            Assert.AreEqual(15.125, clock.ElapsedSeconds);
            Assert.AreEqual(1, clock.Day);
            var restored = JsonUtility.FromJson<TripClock>(JsonUtility.ToJson(clock));
            clock.Advance(104.875);
            restored.Advance(44.875);
            Assert.AreEqual(2, restored.Day);
            Assert.AreEqual(0, restored.Minutes);
            restored.Advance(60);
            Assert.AreEqual(120, restored.ElapsedSeconds);
            Assert.AreEqual(1, clock.Minutes);
            Assert.AreEqual(clock.Minutes, restored.Minutes);
            Assert.AreEqual(clock.Day, restored.Day);
            restored.Advance(2 * 86400);
            Assert.AreEqual(4, restored.Day);
        }

        [Test]
        public void MidnightSeparatesSettlementsAndFuelWithoutPostingTwice()
        {
            string root = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var settings = EconomySettings.Load(Path.Combine(root, "EconomySettings.json"));
                var store = new CompanyProfile.Store(root, settings);
                var company = store.Create("Próba A");
                var clock = new TripClock(1439);
                var ledger = company.Ledger;
                var first = ledger.Accept("A", 500m);
                var second = ledger.Accept("B", 0m);
                var pending = ledger.Accept("C", 0m);
                decimal opening = company.Balance;
                clock.Advance(59.75);
                ledger.ConfirmUnload(first, 120.25m);
                var paid = DeliveryReceipt.Find(ledger.Read(), first);
                DailyStatement.Record(company, paid, clock.ElapsedSeconds);
                var fuel = company.Fuel.Purchase(Guid.NewGuid(), first, 59, 100, 0, 5);
                clock.Advance(0.25);
                ledger.ConfirmUnload(second, 80m);
                DailyStatement.Record(company, DeliveryReceipt.Find(ledger.Read(), second), clock.ElapsedSeconds);
                DailyStatement.Record(company, paid, clock.ElapsedSeconds);
                var other = company.Fuel.Purchase(Guid.NewGuid(), pending, 60, 100, 0, 2);
                decimal closing = company.Balance;
                var report = new DailyStatement(store, clock, settings);
                Assert.AreEqual(2, report.CurrentDay);
                Assert.AreEqual(120.25m, report[1].Revenue);
                Assert.AreEqual(80m, report[2].Revenue);
                Assert.AreEqual(fuel.Cost, report[1].Costs);
                Assert.AreEqual(other.Cost, report[2].Costs);
                Assert.AreEqual(closing - opening, report[1].Result + report[2].Result);
                Assert.AreEqual(0, report.UndatedCount);
                var reopened = new DailyStatement(new CompanyProfile.Store(root, settings), clock, settings);
                Assert.AreEqual(report[1].Result, reopened[1].Result);
                StringAssert.Contains("120,25 PLN", ((Label)reopened.CreateView(1)[2]).text);
                Assert.AreEqual(closing, company.Balance);
                store.Create("Próba B");
                Assert.AreEqual(0m, new DailyStatement(store, clock, settings)[1].Result);
                store.SwitchTo(company.Id);
                ledger.ConfirmUnload(pending, 9m);
                var legacy = new DailyStatement(store, clock, settings);
                Assert.AreEqual(9m, legacy.UndatedRevenue);
                Assert.AreEqual(80m, legacy[2].Revenue);
            }
            finally { Directory.Delete(root, true); }
        }
    }
}
