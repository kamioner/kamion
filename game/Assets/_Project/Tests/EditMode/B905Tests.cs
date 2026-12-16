using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;
using Result = Game.Gameplay.DeliveryLedger.Result;

namespace Game.Tests.EditMode
{
    public sealed class B905Tests
    {
        // WORKING_VALUE: synthetic gate, 100 PLN per trip, tank parameters and times.
        [Test]
        public void ReceiptSharingThirdDeliveryIdKeepsProgressAcrossReplayAndProfiles()
        {
            var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(root, "EconomySettings.json"));
                Assert.AreEqual("PLN", settings.Currency);
                Assert.AreEqual(3, settings.PaidDeliveriesForNewOffers);
                Assert.AreEqual(1, settings.CompaniesPerProfile);
                Assert.AreEqual(0, settings.ReportSimulationHour);
                var gates = new Dictionary<string, Gate>
                {
                    ["route"] = new Gate("region", "client", "gate", "Klient", 1, 2, 3)
                };
                var directory = new CompanyDirectory(CompanyDirectory.Schema, gates.Values);
                var store = new CompanyProfile.Store(root, settings);
                var a = store.Create("A");
                for (int i = 1; i <= 2; i++)
                {
                    Assert.AreEqual(Result.Paid, store.ConfirmUnload(store.Accept("route", 0m), 100m));
                    Check(a, "payment", i, 0);
                }

                var third = store.Accept("route", 0m);
                var number = third.DeliveryId;
                Check(a, "pending", 2, 0);
                Buy(a, number, 2);
                store = new CompanyProfile.Store(root, settings);
                a = store.Active;
                Check(a, "reload", 2, 1);
                Buy(a, number, 2);
                Assert.AreEqual(Result.Paid, store.ConfirmUnload(third, 100m));
                Check(a, "payment", 3, 1);

                var b = store.Create("B");
                var other = store.Accept("route", 0m);
                Buy(b, other.DeliveryId, 0);
                Assert.AreEqual(Result.UnknownDelivery, store.ConfirmUnload(third, 100m));
                Check(b, "foreign", 0, 1);
                store = new CompanyProfile.Store(root, settings);
                Buy(store.Active, other.DeliveryId, 0);
                a = store.SwitchTo(a.Id);
                Check(a, "reload", 3, 1);
                Buy(a, number, 3);
                Assert.AreEqual(Result.AlreadyPaid, store.ConfirmUnload(third, 100m));
                Check(a, "retry", 3, 1);
                Check(new CompanyProfile.Store(root, settings).Active, "final", 3, 1);

                void Buy(CompanyProfile profile, Guid trip, int paid)
                {
                    var receipt = profile.Fuel.Purchase(number, trip, 3, 50, 10, 2);
                    Assert.AreEqual(number, receipt.ReceiptId);
                    Assert.AreEqual(trip, receipt.DeliveryId);
                    Assert.AreEqual(settings.FuelPricePerLitre, receipt.PricePerLitre);
                    Check(profile, "receipt", paid, 1);
                }

                void Check(CompanyProfile profile, string phase, int paid, int receipts)
                {
                    var offers = new CustomerOffers(profile.ReadDeliveries(), directory, gates, settings);
                    var balance = profile.Balance;
                    TestContext.WriteLine($"B905 {profile.DisplayName} {profile.Id} {phase} PLN={balance} paid={offers.PaidCount("client")} unlocked={offers.IsUnlocked("client")}");
                    Assert.AreEqual(receipts, profile.Fuel.Read().Costs.Count);
                    Assert.AreEqual(100m * paid - receipts * 2m * settings.FuelPricePerLitre, balance);
                    Assert.AreEqual(paid, offers.PaidCount("client"));
                    Assert.AreEqual(paid >= settings.PaidDeliveriesForNewOffers, offers.IsUnlocked("client"));
                }
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
