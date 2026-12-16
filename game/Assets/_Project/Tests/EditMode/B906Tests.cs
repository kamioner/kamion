using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public sealed class B906Tests
    {
        // WORKING_VALUE: synthetic checkpoint, pump, clock and opening PLN.
        const double Capacity = 100, Before = 70, Requested = 12;
        const decimal Opening = 500m;
        static readonly Guid Operation = new Guid("90600000-0000-4000-8000-000000000001");

        [Test]
        public void RecoveryChecksIdentityAndUsesActualTopUp()
        {
            string root = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            try
            {
                var ledger = new FuelLedger(root, EconomySettings.Load(Path.Combine(root, "settings.json")));
                var trip = Guid.NewGuid();
                ledger.Purchase(Operation, trip, 60, Capacity, Before, Capacity);
                var snapshot = ledger.Read();
                Assert.AreEqual(Capacity, snapshot.RecoverTank(Operation, trip, Capacity, Before));
                Assert.AreEqual(Before, snapshot.RecoverTank(Guid.NewGuid(), trip, Capacity, Before));
                Assert.Throws<InvalidDataException>(() => snapshot.RecoverTank(Operation, Guid.NewGuid(), Capacity, Before));
                Assert.Throws<InvalidDataException>(() => snapshot.RecoverTank(Operation, trip, Capacity, Capacity));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RestartTwiceThenRetry(bool afterDebit)
        {
            string root = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath,
                Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                string price = Path.Combine(root, "EconomySettings.json");
                var settings = EconomySettings.Load(price);
                var deliveries = new DeliveryLedger(Path.Combine(root, "profile"));
                var trip = deliveries.Accept("pump", Opening);
                var course = new DeliveryFlow(trip, "pump");
                Assert.IsTrue(course.TryApply(trip, 0, DeliveryFlow.Event.Coupled));
                var control = new FuelLedger(Path.Combine(root, "control"), settings);
                double expected = Before;
                var receipt = Pump(control).TryRefuel(course, Operation, 60, Vector3.zero,
                    false, Capacity, ref expected, Requested);
                Assert.AreEqual(Operation, receipt.ReceiptId);
                Assert.AreEqual(Before + Requested, expected);
                decimal paid = Opening - (decimal)Requested * settings.FuelPricePerLitre;
                Check("control", control.Read(), expected, true);

                string checkpoint = Path.Combine(root, "pending");
                using (var writer = new BinaryWriter(File.Create(checkpoint)))
                {
                    writer.Write(Operation.ToByteArray());
                    writer.Write(trip.ToByteArray());
                    writer.Write(Before);
                }

                var fuel = new FuelLedger(root, settings);
                double tank = Before;
                void Interrupt()
                {
                    if (afterDebit)
                        fuel.Purchase(Operation, trip, 60, Capacity, tank, Requested);
                    else
                        tank = RefuelVolume.Calculate(Capacity, tank, Requested).FinalLitres;
                    throw new IOException("Simulated stop");
                }
                Assert.Throws<IOException>(Interrupt);
                Trace("stop", fuel.Read(), tank);
                Assert.AreEqual(afterDebit ? Before : expected, tank);
                Assert.AreEqual(afterDebit ? 1 : 0, fuel.Read().Costs.Count);

                for (int i = 1; i <= 2; i++)
                {
                    fuel = new FuelLedger(root, EconomySettings.Load(price));
                    using var reader = new BinaryReader(File.OpenRead(checkpoint));
                    var id = new Guid(reader.ReadBytes(16));
                    var savedTrip = new Guid(reader.ReadBytes(16));
                    var snapshot = fuel.Read();
                    tank = snapshot.RecoverTank(id, savedTrip, Capacity, reader.ReadDouble());
                    Assert.AreEqual(Operation, id);
                    Check("restart" + i, snapshot, tank, afterDebit);
                }
                Pump(fuel).TryRefuel(course, Operation, 60, Vector3.zero, false, Capacity, ref tank, Requested);
                Check("retry", fuel.Read(), tank, true);

                FuelStation Pump(FuelLedger ledger) => new FuelStation(Vector3.zero, 5, ledger, deliveries);

                void Trace(string phase, FuelLedger.Snapshot snapshot, double litres)
                {
                    TestContext.WriteLine(FormattableString.Invariant(
                        $"B906 {phase} afterDebit={afterDebit} id={Operation} count={snapshot.Costs.Count} PLN={snapshot.NetBalance(deliveries.Read())} L={litres}"));
                }

                void Check(string phase, FuelLedger.Snapshot snapshot, double litres, bool committed)
                {

                    Trace(phase, snapshot, litres);
                    Assert.AreEqual(committed ? 1 : 0, snapshot.Costs.Count);
                    Assert.AreEqual(committed ? paid : Opening, snapshot.NetBalance(deliveries.Read()));
                    if (committed)
                    {
                        Assert.AreEqual(receipt.ReceiptId, snapshot.Costs[0].ReceiptId);
                        Assert.AreEqual(trip, snapshot.Costs[0].DeliveryId);
                        Assert.AreEqual(receipt.Litres, snapshot.Costs[0].Litres);
                    }
                    Assert.AreEqual(committed ? expected : Before, litres);
                }
            }
            finally { Directory.Delete(root, true); }
        }
    }
}
