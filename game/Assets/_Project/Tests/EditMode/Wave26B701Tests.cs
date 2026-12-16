using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using Stage = Game.Gameplay.DeliveryFlow.Stage;

namespace Game.Tests
{
    // All coordinates, IDs and amounts in these fixtures are WORKING_VALUE.
    public sealed class Wave26B701Tests
    {
        string profile;
        string Book => Path.Combine(profile, "deliveries.bin");

        [SetUp]
        public void Start() => profile = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void Clean() => Directory.Delete(profile, true);

        (Guid id, string json, decimal balance) Save(Stage stage)
        {
            var ledger = new DeliveryLedger(Book);
            var id = ledger.Accept("job", 50m);
            var flow = new DeliveryFlow(id, "job");
            if (stage == Stage.AtDock)
            {
                Assert.IsTrue(flow.TryApply(id, 0, DeliveryFlow.Event.Coupled));
                Assert.IsTrue(flow.TryApply(id, 1, DeliveryFlow.Event.DockReached));
            }
            var point = new DriveCheckpoint
            {
                version = DriveCheckpoint.CurrentVersion, regionId = "r", roadId = "s",
                tripId = id.ToString(), lane = 1,
                tractor = new DriveCheckpoint.Member { east = 12.5, north = 24.25 },
                trailer = new DriveCheckpoint.Member { east = 10, north = 20 }
            };
            var before = (id, point.ToJson(), ledger.Read().Balance);
            Assert.AreEqual(SaveVersionGate.Result.Allowed,
                new DeliveryRecovery(profile).AutoSave(point, flow));
            return before;
        }

        [TestCase(Stage.AwaitingCoupling)]
        [TestCase(Stage.AtDock)]
        public void TwoRestartsPreserveSession(Stage stage)
        {
            var before = Save(stage);
            var bytes = File.ReadAllBytes(Book);
            for (int read = 1; read <= 2; read++)
            {
                Assert.AreEqual(YardResume.Result.Continue,
                    YardResume.Restore(profile, "r", 12.5, 23, 14, 24.25, out var point, out var flow));
                Assert.AreEqual(before.id, flow.DeliveryId);
                Assert.AreEqual("job", flow.DefinitionId);
                Assert.AreEqual(stage, flow.Current);
                Assert.AreEqual(before.json, point.ToJson());
                var snapshot = new DeliveryLedger(Book).Read();
                Assert.AreEqual(before.balance, snapshot.Balance);
                Assert.AreEqual(1, snapshot.Deliveries.Count);
                TestContext.WriteLine($"read={read} id={flow.DeliveryId} stage={flow.Current} " +
                    $"east={point.tractor.east} north={point.tractor.north} " +
                    $"balance={snapshot.Balance} entries={snapshot.Deliveries.Count}");
            }
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Book));
        }

        static void CheckUnavailable(string directory, YardResume.Result expected,
            string region = "r", double east = 15, double north = 25)
        {
            Assert.AreEqual(expected, YardResume.Restore(directory, region, 9, 19, east, north,
                out var point, out var flow));
            Assert.IsNull(point);
            Assert.IsNull(flow);
        }

        [TestCase("R", 15, 25)]
        [TestCase("r", 11, 25)]
        [TestCase("r", 15, 21)]
        public void RequiresRegionAndTractorInside(string region, double east, double north)
        {
            Save(Stage.AwaitingCoupling);
            CheckUnavailable(profile, YardResume.Result.NoMatch, region, east, north);
        }

        [Test]
        public void OtherProfileCannotResumeCopiedCheckpoint()
        {
            Save(Stage.AtDock);
            var other = Directory.CreateDirectory(Path.Combine(profile, "other")).FullName;
            new DeliveryLedger(Path.Combine(other, "deliveries.bin")).Accept("job", 50m);
            CheckUnavailable(other, YardResume.Result.NoMatch);
            File.Copy(Path.Combine(profile, DeliveryRecovery.FileName),
                Path.Combine(other, DeliveryRecovery.FileName));
            CheckUnavailable(other, YardResume.Result.NoMatch);
        }

        [Test]
        public void PaymentClosesStaleDockSave()
        {
            var before = Save(Stage.AtDock);
            Assert.AreEqual(DeliveryLedger.Result.Paid,
                new DeliveryLedger(Book).ConfirmUnload(before.id, 25m));
            var bytes = File.ReadAllBytes(Book);
            CheckUnavailable(profile, YardResume.Result.Completed);
            CheckUnavailable(profile, YardResume.Result.Completed);
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Book));
            var snapshot = new DeliveryLedger(Book).Read();
            Assert.AreEqual(before.balance + 25m, snapshot.Balance);
            Assert.AreEqual(1, snapshot.Deliveries.Count);
        }
    }
}
