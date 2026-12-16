using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Result = Game.Gameplay.DeliveryLedger.Result;

namespace Game.Tests.EditMode
{
    public sealed class Wave28B808Tests
    {
        // WORKING_VALUE: synthetic client, gate, opening balance and payments in PLN.
        [Test]
        public void LateThirdPaymentBelongsOnlyToAcceptingProfile()
        {
            var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(root.FullName, "absent.json"));
                var gates = new Dictionary<string, CompanyDirectory.Gate>
                {
                    ["job"] = new CompanyDirectory.Gate("region", "client", "gate", "Depot", 1, 2, 3)
                };
                var directory = new CompanyDirectory(CompanyDirectory.Schema, gates.Values);
                var store = new CompanyProfile.Store(root.FullName, settings);
                var a = store.Create("Depot");
                for (int i = 0; i < 2; i++)
                    Assert.AreEqual(Result.Paid, store.ConfirmUnload(store.Accept("job", 100m), 10m));
                var third = store.Accept("job", 100m);
                Assert.AreEqual(a.Id, third.ProfileId);
                var b = store.Create("Depot");
                Assert.AreNotEqual(a.Id, b.Id);

                // Replay the exact same pending ledger with and without the profile check.
                var source = Path.Combine(a.DirectoryPath, "deliveries.bin");
                var target = Path.Combine(b.DirectoryPath, "deliveries.bin");
                File.Copy(source, target);
                Check("start A", a, 2);
                Check("start B", b, 2);
                Assert.AreEqual(Result.Paid, b.Ledger.ConfirmUnload(third.DeliveryId, 10m));
                Check("local ID only B", b, 3);
                File.Copy(source, target, true);

                Assert.AreEqual(Result.UnknownDelivery, store.ConfirmUnload(third, 10m));
                Assert.AreEqual(Result.UnknownDelivery, store.ConfirmUnload(third, 10m));
                Check("late B", b, 2);
                Check("waiting A", a, 2);
                store.SwitchTo(a.Id);
                Assert.AreEqual(Result.Paid, store.ConfirmUnload(third, 10m));
                store = new CompanyProfile.Store(root.FullName, settings);
                Assert.AreEqual(Result.AlreadyPaid, store.ConfirmUnload(third, 10m));
                Check("retry A", store.Active, 3);
                store.SwitchTo(b.Id);
                Assert.AreEqual(Result.UnknownDelivery, store.ConfirmUnload(third, 10m));
                Check("retry B", store.Active, 2);

                void Check(string phase, CompanyProfile profile, int paid)
                {
                    var snapshot = profile.ReadDeliveries();
                    var receipt = DeliveryReceipt.Find(snapshot, third.DeliveryId);
                    var offers = new CustomerOffers(snapshot, directory, gates, settings);
                    var count = offers.PaidCount("client");
                    var unlocked = offers.IsUnlocked("client");
                    var balance = profile.Balance;
                    TestContext.WriteLine($"{phase} profile={profile.Id} trip={receipt.DeliveryId} PLN={balance} paid={count} unlocked={unlocked}");
                    Assert.AreEqual(paid == 3 ? DeliveryReceipt.Status.Paid : DeliveryReceipt.Status.Pending, receipt.State);
                    Assert.AreEqual(100m + paid * 10m, balance);
                    Assert.AreEqual(paid, count);
                    Assert.AreEqual(paid == 3, unlocked);
                }
            }
            finally { root.Delete(true); }
        }
    }
}
