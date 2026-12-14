using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DockModes;
using Stage = Game.Gameplay.DeliveryFlow.Stage;

namespace Game.Tests
{
    public sealed class Wave19ColdChainTests
    {
        // WORKING_VALUE: fictional catalog, positions, equipment and PLN. Trade link UNVERIFIED.
        const string Reefer = "chlodnia-A";
        const decimal PricePln = 321.50m;
        readonly CompanyDirectory.Gate sender = new("sokolka", "mleczarnia-A", "rampa", "Sokółka A", 0, 0, 0);
        readonly CompanyDirectory.Gate warehouse = new("bielsk-podlaski", "magazyn-B", "dok", "Bielsk B", 1, 0, 0);
        readonly CompanyDirectory.Gate shop = new("bielsk-podlaski", "sklep", "dok", "Sklep", 2, 0, 0);
        readonly CompanyDirectory.Gate side = new("bielsk-podlaski", "magazyn-B", "bok", "Bielsk B", 1, 1, 0);
        Guid id;
        DeliveryFlow.ColdChain contract;
        int payments;
        DeliveryLedger.Result result;

        [SetUp]
        public void Accept()
        {
            var directory = new CompanyDirectory(CompanyDirectory.Schema, new[] { sender, warehouse, shop, side });
            id = Guid.NewGuid();
            payments = 0;
            result = DeliveryLedger.Result.Paid;
            contract = new DeliveryFlow.ColdChain(id, "nabial-A-B", directory, sender, warehouse,
                Reefer, PricePln, (key, amount) =>
                {
                    Assert.That(key, Is.EqualTo(id));
                    Assert.That(amount, Is.EqualTo(PricePln));
                    if (result == DeliveryLedger.Result.Paid) payments++;
                    return result;
                });
        }

        void Observe(int sequence, CompanyDirectory.Gate gate, Operation operation, bool accepted,
            Stage expected, int paid = 0, string trailer = Reefer, bool coupled = true,
            Cargo cargo = Cargo.ChilledPallets, Dock dock = Dock.Ramp, Guid? key = null)
        {
            bool changed = contract.TryTransfer(key ?? id, sequence, gate.RegionId, gate.CompanyId,
                gate.GateId, trailer, coupled, operation, cargo, dock);
            TestContext.WriteLine($"{sequence} {gate.RegionId}/{gate.CompanyId}/{gate.GateId} " +
                $"{operation} {cargo} {dock} {trailer} coupled={coupled} accepted={changed} " +
                $"stage={contract.Current} payments={payments}");
            Assert.That(changed, Is.EqualTo(accepted));
            Assert.That(contract.Current, Is.EqualTo(expected));
            Assert.That(payments, Is.EqualTo(paid));
        }

        [Test]
        public void SokolkaToBielsk_OnlyWarehouseSettlesOnce()
        {
            Observe(0, warehouse, Operation.Receive, false, Stage.AwaitingCoupling);
            Observe(1, sender, Operation.Dispatch, false, Stage.AwaitingCoupling, trailer: "cysterna");
            Observe(2, sender, Operation.Dispatch, false, Stage.AwaitingCoupling, coupled: false);
            Observe(3, sender, Operation.Dispatch, false, Stage.AwaitingCoupling, cargo: Cargo.TankerMilk);
            Observe(4, sender, Operation.Dispatch, false, Stage.AwaitingCoupling, dock: Dock.Yard);
            Observe(5, shop, Operation.Dispatch, false, Stage.AwaitingCoupling);
            Observe(6, sender, Operation.Dispatch, true, Stage.Driving);
            Observe(7, sender, Operation.Dispatch, false, Stage.Driving);
            Observe(8, shop, Operation.Receive, false, Stage.Driving);
            Observe(8, warehouse, Operation.Receive, false, Stage.Driving);
            Observe(9, side, Operation.Receive, false, Stage.Driving);
            Observe(10, warehouse, Operation.Receive, false, Stage.Driving, trailer: "chlodnia-B");
            Observe(11, warehouse, Operation.Receive, false, Stage.Driving, dock: Dock.Yard);
            Observe(12, warehouse, Operation.Receive, false, Stage.Driving, key: Guid.NewGuid());
            Observe(12, warehouse, Operation.Receive, true, Stage.Unloaded, 1);
            Observe(12, warehouse, Operation.Receive, false, Stage.Unloaded, 1);
            Observe(13, warehouse, Operation.Receive, false, Stage.Unloaded, 1);
        }

        [Test]
        public void MissingLedgerEntry_RetryOnlyAtWarehouse()
        {
            Observe(0, sender, Operation.Dispatch, true, Stage.Driving);
            result = DeliveryLedger.Result.UnknownDelivery;
            Observe(1, warehouse, Operation.Receive, false, Stage.AtDock);
            result = DeliveryLedger.Result.Paid;
            Observe(2, shop, Operation.Receive, false, Stage.AtDock);
            Observe(3, warehouse, Operation.Receive, true, Stage.Unloaded, 1);
        }
    }
}
