using System;
using System.IO;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static Game.Core.SaveCohort;
using Result = Game.Core.SaveVersionGate.Result;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trip, fuel and PLN balance.
    public sealed class B907Tests
    {
        const string Drive = "{\"version\":1,\"regionId\":\"r\",\"roadId\":\"s\",\"tripId\":\"trip\",\"lane\":1,\"tractor\":{\"east\":1,\"north\":2,\"height\":3,\"yawDegrees\":4},\"trailer\":{\"east\":5,\"north\":6,\"height\":7,\"yawDegrees\":8}}";

        [Serializable] public class TractorData { public int fuel; }
        [Serializable] public class LedgerData { public int pln; }

        [TestCase(Part.Tractor)]
        [TestCase(Part.Drive)]
        [TestCase(Part.Ledger)]
        public void RejectBeforePublishingThenRecover(Part changed)
        {
            var data = new[] { Drive, "{\"fuel\":42}", "{\"pln\":150}" };
            var headers = new Header[3];
            for (int i = 0; i < headers.Length; i++)
                headers[i] = new Header("A", 1, (Part)i, Fingerprint(data[i]));

            var live = ("old", 7, 20);
            Integrity Load()
            {
                var before = live;
                bool ok = TryRead("A", headers, h => data[(int)h.Member],
                    out var drive, out var tractor, out var ledger, out var status);
                if (ok)
                    live = (drive.tripId, JsonUtility.FromJson<TractorData>(tractor).fuel,
                        JsonUtility.FromJson<LedgerData>(ledger).pln);
                else
                {
                    Assert.IsNull(drive);
                    Assert.IsNull(tractor);
                    Assert.IsNull(ledger);
                }
                TestContext.WriteLine($"{changed} {status} {before} -> {live}");
                return status;
            }

            var initial = live;
            int index = (int)changed;
            string original = data[index];
            data[index] = original.Replace("trip\"", "trix\"").Replace("42", "43").Replace("150", "151");
            Assert.AreNotEqual(original, data[index]);
            Assert.AreEqual(Integrity.Mismatch, Load());
            Assert.AreEqual(initial, live);
            data[index] = original;
            Assert.AreEqual(Integrity.Verified, Load());
            Assert.AreEqual(("trip", 42, 150), live);

            for (int i = 0; i < headers.Length; i++)
            {
                headers[i] = new Header("A", 1, (Part)i, "old-" + i);
                Assert.AreEqual(i == 2 ? Integrity.LegacyWithoutFingerprint : Integrity.Mismatch, Load());
            }
        }

        [Test]
        public void DeliveryRecordChecksStageAndCheckpointAndReadsLegacy()
        {
            string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var id = new DeliveryLedger(Path.Combine(dir, "deliveries.bin")).Accept("job", 50m);
                var point = DriveCheckpointFromFixture();
                point.tripId = id.ToString();
                var recovery = new DeliveryRecovery(dir);
                var flow = new DeliveryFlow(id, "job");
                Assert.AreEqual(Result.Allowed, recovery.AutoSave(point, flow));
                string path = Path.Combine(dir, DeliveryRecovery.FileName);
                string json = File.ReadAllText(path);
                foreach (string bad in new[] { json.Replace("AwaitingCoupling", "AtDock"),
                    json.Replace("roadId", "roadIx"), json.Replace("sha256:", "sha257:") })
                {
                    Assert.AreNotEqual(json, bad);
                    File.WriteAllText(path, bad);
                    Assert.AreEqual(Result.Invalid, recovery.Restore(out var p, out var f, out var status));
                    Assert.AreEqual(Integrity.Mismatch, status);
                    Assert.IsNull(p);
                    Assert.IsNull(f);
                    Assert.AreEqual(Result.Invalid, recovery.AutoSave(point, flow));
                    Assert.AreEqual(bad, File.ReadAllText(path));
                }
                File.WriteAllText(path, json.Substring(0, json.IndexOf(",\"fingerprint\"", StringComparison.Ordinal)) + "}");
                Assert.AreEqual(Result.Allowed, recovery.Restore(out _, out _, out var legacy));
                Assert.AreEqual(Integrity.LegacyWithoutFingerprint, legacy);
                File.WriteAllText(path, json);
                Assert.AreEqual(Result.Allowed, recovery.Restore(out _, out _, out var verified));
                Assert.AreEqual(Integrity.Verified, verified);
            }
            finally { Directory.Delete(dir, true); }
        }

        static DriveCheckpoint DriveCheckpointFromFixture() => JsonUtility.FromJson<DriveCheckpoint>(Drive);
    }
}
