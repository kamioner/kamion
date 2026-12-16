using System;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.CompanyDirectory.Gate;
using Result = Game.Gameplay.DeliveryLedger.Result;

namespace Game.Tests.EditMode
{
    public sealed class Wave29B826Tests
    {
        // WORKING_VALUE: synthetic catalogue, positions and payments in PLN.
        [Test]
        public void RenamedBranchKeepsProgressWhenAnotherCompanyTakesItsOldName()
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                var settings = EconomySettings.Load(Path.Combine(folder.FullName, "EconomySettings.json"));
                int threshold = settings.PaidDeliveriesForNewOffers;
                Assert.AreEqual(3, threshold, "D102");
                var path = Path.Combine(folder.FullName, "ledger");
                var ledger = new DeliveryLedger(path);
                const string oldName = "Oddzial Polnoc";
                var original = new Gate("region", "A", "gate", oldName, 1, 2, 3);
                var renamed = new Gate("region", "A", "gate", "Oddzial Zachod", 1, 2, 3);
                var other = new Gate("region", "B", "gate", oldName, 4, 5, 6);

                for (int i = 0; i < 2; i++)
                    Assert.AreEqual(Result.Paid, ledger.ConfirmUnload(ledger.Accept("route", 0m), 10m));

                var before = ledger.Read();
                Check("original", before, original, 2, 1);
                Check("renamed", before, renamed, 2, 1);
                var third = ledger.Accept("route", 0m);
                Assert.AreEqual(Result.Paid, ledger.ConfirmUnload(third, 10m));
                Check("third", ledger.Read(), renamed, 3, 0);
                Assert.AreEqual(Result.AlreadyPaid, ledger.ConfirmUnload(third, 10m));
                Check("retry", ledger.Read(), renamed, 3, 0);
                ledger.Accept("route", 0m);
                Check("pending", ledger.Read(), renamed, 3, 0);
                Check("reload", new DeliveryLedger(path).Read(), renamed, 3, 0);

                void Check(string phase, DeliveryLedger.Snapshot snapshot, Gate branch, int paid, int remaining)
                {
                    var gates = new Dictionary<string, Gate> { ["route"] = branch, ["other"] = other };
                    var directory = new CompanyDirectory(CompanyDirectory.Schema, gates.Values);
                    var offers = new CustomerOffers(snapshot, directory, gates, settings);
                    var history = new PaidClients(snapshot, new Dictionary<string, string>
                    {
                        ["route"] = branch.CompanyId, ["other"] = other.CompanyId
                    });
                    Assert.AreEqual(1, history.Clients.Count);
                    Assert.AreEqual("A", history.Clients[0].ClientId);
                    Assert.AreEqual(paid, history.Clients[0].DeliveryCount);
                    foreach (var gate in gates.Values)
                    {
                        string id = gate.CompanyId;
                        int left = ClientProgress.Remaining(history, id, threshold);
                        int count = offers.PaidCount(id);
                        bool unlocked = offers.IsUnlocked(id);
                        TestContext.WriteLine($"{phase} {id} {gate.CompanyName} paid={count} remaining={left} unlocked={unlocked}");
                        Assert.AreEqual(id == "A" ? paid : 0, count);
                        Assert.AreEqual(id == "A" ? remaining : threshold, left);
                        Assert.AreEqual(id == "A" && remaining == 0, unlocked);
                    }
                }
            }
            finally
            {
                folder.Delete(true);
            }
        }
    }
}
