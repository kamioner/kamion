using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public sealed class Wave26B704Tests
    {
        // WORKING_VALUE: synthetic company, amounts and simulation timeline.
        string folder;
        DeliveryLedger ledger;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(UnityEngine.Application.dataPath, "..", "..", "artifacts",
                "g26-polnoc-s25", Guid.NewGuid().ToString("N"));
            ledger = new DeliveryLedger(Path.Combine(folder, "profile"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        CashEvent Pay(TimeSpan time, decimal amount)
        {
            var id = ledger.Accept("route", 0m);
            Assert.AreEqual(DeliveryLedger.Result.Paid, ledger.ConfirmUnload(id, amount));
            var delivery = ledger.Read().Deliveries;
            var entry = MidnightSettlement.FromConfirmed(delivery[delivery.Count - 1], time);
            Assert.AreEqual(id, entry.Id);
            Assert.AreEqual(time, entry.SimulationTime);
            Assert.AreEqual(amount, entry.SignedPln);
            return entry;
        }

        [Test]
        public void MidnightPaymentChangesBalanceImmediatelyButAppearsInNextReport()
        {
            var midnight = TimeSpan.FromDays(1);
            var before = Pay(midnight.Add(TimeSpan.FromTicks(-1)), 10m);
            var at = Pay(midnight, 20m);
            Assert.AreEqual(30m, ledger.Read().Balance);
            var closed = CompanyDaySeries.Project(0, 0m, new[] { before, at }, midnight);
            Assert.AreEqual(1, closed.Count);
            CollectionAssert.AreEqual(new[] { before.Id }, closed[0].EventIds);
            Assert.AreEqual(10m, closed[0].CalculatedClosingPln);

            var after = Pay(midnight.Add(TimeSpan.FromTicks(1)), 40m);
            Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, ledger.ConfirmUnload(at.Id, 99m));
            var replay = MidnightSettlement.FromConfirmed(ledger.Read().Deliveries[1], midnight);
            var journal = new[] { before, at, after, replay };
            var days = CompanyDaySeries.Project(0, 0m, journal, midnight + midnight);
            Assert.AreEqual(2, days.Count);
            CollectionAssert.AreEqual(new[] { before.Id }, days[0].EventIds);
            CollectionAssert.AreEqual(new[] { at.Id, after.Id }, days[1].EventIds);
            Assert.AreEqual(10m, days[1].OpeningPln);
            Assert.AreEqual(70m, days[1].CalculatedClosingPln);
            Assert.AreEqual(70m, ledger.Read().Balance);
        }

        [Test]
        public void PausedClockKeepsDayOpenEvenAfterPayment()
        {
            var paused = TimeSpan.FromTicks(TimeSpan.TicksPerDay - 1);
            var journal = new[] { Pay(paused, 0m) };
            Assert.IsEmpty(CompanyDaySeries.Project(0, 0m, journal, paused));
            Assert.IsEmpty(CompanyDaySeries.Project(0, 0m, journal, paused));
            var closed = CompanyDaySeries.Project(0, 0m, journal, TimeSpan.FromDays(1));
            CollectionAssert.AreEqual(new[] { journal[0].Id }, closed[0].EventIds);
        }

        [Test]
        public void UnpaidDeliveryCannotProduceCashEvent()
        {
            ledger.Accept("route", 0m);
            var pending = ledger.Read().Deliveries[0];
            Assert.Throws<ArgumentException>(() => MidnightSettlement.FromConfirmed(pending, TimeSpan.Zero));
        }
    }
}
