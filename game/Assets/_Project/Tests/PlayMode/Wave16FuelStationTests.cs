using System;
using System.IO;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic Knyszyn pump, tank, clock and opening balance.
    public sealed class Wave16FuelStationTests
    {
        readonly Vector3 nozzle = new Vector3(12, 1, -8);
        string directory;
        DeliveryLedger deliveries;
        DeliveryFlow course;
        EconomySettings settings;
        FuelLedger fuel;
        FuelStation station;
        double tank;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            settings = EconomySettings.Load(Path.Combine(directory, "EconomySettings.json"));
            deliveries = new DeliveryLedger(Path.Combine(directory, "deliveries.bin"));
            course = new DeliveryFlow(deliveries.Accept("knyszyn", 500m), "knyszyn");
            Assert.IsTrue(course.TryApply(course.DeliveryId, 0, DeliveryFlow.Event.Coupled));
            tank = 70;
            OpenPump();
        }

        void OpenPump()
        {
            fuel = new FuelLedger(directory, settings);
            station = new FuelStation(nozzle, 5, fuel, deliveries);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        void CheckState(double litres, int count, decimal bought)
        {
            var snapshot = fuel.Read();
            Assert.AreEqual(litres, tank);
            Assert.AreEqual(count, snapshot.Costs.Count);
            Assert.AreEqual(500m - bought * settings.FuelPricePerLitre, snapshot.NetBalance(deliveries.Read()));
            Assert.AreEqual(DeliveryFlow.Stage.Driving, course.Current);
        }

        [TestCase(4.001f, false)]
        [TestCase(4f, true)]
        [TestCase(0f, true)]
        public void RejectedAttemptLeavesStateIntact(float height, bool running)
        {
            var filler = nozzle + new Vector3(3, height, 0);
            Assert.IsNull(station.TryRefuel(course, Guid.NewGuid(), 60, filler, running, 100, ref tank, 10));
            CheckState(70, 0, 0);
        }

        [Test]
        public void ExactBoundaryRetryAndFullTank()
        {
            var id = Guid.NewGuid();
            var filler = nozzle + new Vector3(3, 4, 0);
            var receipt = station.TryRefuel(course, id, 60, filler, false, 100, ref tank, 10);
            Assert.AreEqual(course.DeliveryId, receipt.DeliveryId);
            Assert.AreEqual(id, receipt.ReceiptId);
            Assert.AreEqual("PLN", settings.Currency);
            Assert.AreEqual(10m * settings.FuelPricePerLitre, receipt.Cost);
            CheckState(80, 1, 10);

            OpenPump();
            Assert.IsNull(station.TryRefuel(course, id, 61, filler, false, 100, ref tank, 50));
            CheckState(80, 1, 10);
            var topUp = station.TryRefuel(course, Guid.NewGuid(), 62, filler, false, 100, ref tank, 50);
            Assert.AreEqual(20m, topUp.Litres);
            CheckState(100, 2, 30);
            Assert.IsNull(station.TryRefuel(course, Guid.NewGuid(), 63, filler, false, 100, ref tank, 5));
            CheckState(100, 2, 30);
        }

        [Test]
        public void UnknownOrInactiveCourseCannotBuy()
        {
            var unknown = new DeliveryFlow(Guid.NewGuid(), "knyszyn");
            unknown.TryApply(unknown.DeliveryId, 0, DeliveryFlow.Event.Coupled);
            Assert.IsNull(station.TryRefuel(unknown, Guid.NewGuid(), 60, nozzle, false, 100, ref tank, 10));
            CheckState(70, 0, 0);
            Assert.IsTrue(course.TryApply(course.DeliveryId, 1, DeliveryFlow.Event.DockReached));
            Assert.IsNull(station.TryRefuel(course, Guid.NewGuid(), 61, nozzle, false, 100, ref tank, 10));
            Assert.AreEqual(DeliveryFlow.Stage.AtDock, course.Current);
            Assert.AreEqual(70d, tank);
            Assert.IsEmpty(fuel.Read().Costs);
        }
    }
}
