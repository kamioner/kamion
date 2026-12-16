using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Core.SaveCohort;
using Result = Game.Core.SaveVersionGate.Result;

namespace Game.Tests.EditMode
{
    public sealed class B941Tests
    {
        const string Drive = "{\"version\":1,\"regionId\":\"r\",\"roadId\":\"s\",\"tripId\":\"trip\",\"lane\":1,\"tractor\":{\"east\":1,\"north\":2,\"height\":3,\"yawDegrees\":4},\"trailer\":{\"east\":5,\"north\":6,\"height\":7,\"yawDegrees\":8}}";
        // WORKING_VALUE: deterministic v1 fixture, amounts in PLN.
        const int Count = 1024;
        static Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);

        static void Seed(string path, decimal opening)
        {
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(1);
            writer.Write(opening);
            writer.Write(Count);
            for (int i = 1; i <= Count; i++)
            {
                writer.Write(Id(i).ToByteArray());
                writer.Write("kurs-ł");
                writer.Write(i != Count);
                if (i != Count) writer.Write(10m);
            }
        }

        static void Measure(string step, Action action, long writes, long expectedBytes = 0)
        {
            long calls = DeliveryLedger.SerializationCount;
            long header = DeliveryLedger.SerializedHeaderBytes;
            long content = DeliveryLedger.SerializedContentBytes;
            action();
            calls = DeliveryLedger.SerializationCount - calls;
            header = DeliveryLedger.SerializedHeaderBytes - header;
            content = DeliveryLedger.SerializedContentBytes - content;
            TestContext.WriteLine($"B941 {step} calls={calls} header={header} content={content}");
            Assert.AreEqual(writes, calls);
            Assert.AreEqual(writes * 24, header);
            Assert.AreEqual(expectedBytes, content);
        }

        [Test]
        public void StopsPaymentAndPreviousVerifiedCopy()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var id = Id(Count);
                Assert.IsTrue(DriveCheckpoint.TryFromJson(Drive, out var point));
                point.tripId = id.ToString();
                var flow = new DeliveryFlow(id, "kurs-ł");
                string Prepare(string profile, decimal opening)
                {
                    string dir = Directory.CreateDirectory(Path.Combine(root, profile)).FullName;
                    Seed(Path.Combine(dir, "deliveries.bin"), opening);
                    return dir;
                }
                string a = Prepare("A", 0m), b = Prepare("B", 50m);
                string path = Path.Combine(a, "deliveries.bin");
                var book = new DeliveryLedger(path);
                void Stop(string dir)
                {
                    var recovery = new DeliveryRecovery(dir);
                    Assert.AreEqual(Result.Allowed, recovery.AutoSave(point, flow));
                    Assert.AreEqual(Result.Allowed, recovery.Restore(out _, out _, out var status));
                    Assert.AreEqual(Integrity.Verified, status);
                }
                Measure("A1", () => Stop(a), 0);
                Measure("A2", () => Stop(a), 0);
                Measure("B", () => Stop(b), 0);
                Measure("A3", () => Stop(a), 0);
                var copies = new string[2][];
                var headers = new Header[2][];
                void Copy(int generation)
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    TestContext.WriteLine($"B941 generation={generation} copied={bytes.Length}");
                    var parts = copies[generation] = new[] { point.ToJson(), "{}", Convert.ToBase64String(bytes) };
                    headers[generation] = new Header[3];
                    for (int i = 0; i < parts.Length; i++)
                        headers[generation][i] = new Header("A", generation, (Part)i, Fingerprint(parts[i]));
                }
                Measure("copy0", () => Copy(0), 0);
                Measure("payment", () => Assert.AreEqual(DeliveryLedger.Result.Paid,
                    book.ConfirmUnload(id, 10m)), 1, Count * 41);
                Measure("A4", () => Stop(a), 0);
                Measure("repeat", () => Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid,
                    book.ConfirmUnload(id, 10m)), 0);
                Measure("copy1", () => Copy(1), 0);
                Assert.AreEqual(50m + (Count - 1) * 10m,
                    new DeliveryLedger(Path.Combine(b, "deliveries.bin")).Read().Balance);

                void Verify(int generation)
                {
                    Assert.IsTrue(TryRead("A", headers[generation], h => copies[h.Generation][(int)h.Member],
                        out var drive, out _, out var data, out var integrity));
                    Assert.AreEqual(Integrity.Verified, integrity);
                    Assert.AreEqual(point.tripId, drive.tripId);
                    string restored = Path.Combine(root, "restored.bin");
                    File.WriteAllBytes(restored, Convert.FromBase64String(data));
                    var balance = new DeliveryLedger(restored).Read().Balance;
                    Assert.AreEqual((Count - 1 + generation) * 10m, balance);
                    TestContext.WriteLine($"B941 generation={generation} integrity={integrity} PLN={balance}");
                }
                Verify(0);
                Verify(1);
                copies[1][2] = copies[0][2];
                Assert.IsFalse(TryRead("A", headers[1], h => copies[h.Generation][(int)h.Member],
                    out var rejected, out var tractor, out var ledger, out var mismatch));
                Assert.AreEqual(Integrity.Mismatch, mismatch);
                TestContext.WriteLine($"B941 damaged generation=1 integrity={mismatch}");
                Assert.IsNull(rejected);
                Assert.IsNull(tractor);
                Assert.IsNull(ledger);
                Verify(0);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
