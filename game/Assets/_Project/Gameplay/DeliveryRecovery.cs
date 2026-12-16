using System;
using System.IO;
using Game.Core;
using UnityEngine;
using Stage = Game.Gameplay.DeliveryFlow.Stage;
using Result = Game.Core.SaveVersionGate.Result;

namespace Game.Gameplay
{
    // One active trip per profile. The ledger remains the sole writer of payments.
    public sealed class DeliveryRecovery
    {
        public const string FileName = "delivery.json";
        const int Version = 1;
        readonly string path;
        readonly DeliveryLedger ledger;

        [Serializable]
        sealed class Record
        {
            public int version;
            public string checkpoint;
            public string stage;
            public string fingerprint;

            // The payment journal can advance independently after a crash.
            public string ComputeFingerprint() => SaveCohort.Fingerprint(stage + "\n" + checkpoint);
        }

        public DeliveryRecovery(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException(nameof(directory));
            path = Path.GetFullPath(Path.Combine(directory, FileName));
            ledger = new DeliveryLedger(Path.Combine(directory, "deliveries.bin"));
        }

        static Result Decode(string json, out DriveCheckpoint point, out Stage stage,
            out SaveCohort.Integrity integrity)
        {
            integrity = SaveCohort.Integrity.Unknown;
            point = null;
            stage = default;
            var gate = SaveVersionGate.Check(json, Version);
            if (gate != Result.Allowed) return gate;
            var record = JsonUtility.FromJson<Record>(json);
            if (!Game.Core.Settings.UserJson.ReadObjectOrNull(json).ContainsKey(nameof(Record.fingerprint)))
                integrity = SaveCohort.Integrity.LegacyWithoutFingerprint;
            else if (record.fingerprint != record.ComputeFingerprint())
            {
                integrity = SaveCohort.Integrity.Mismatch;
                return Result.Invalid;
            }
            else integrity = SaveCohort.Integrity.Verified;
            if (!Enum.TryParse(record.stage, out stage) || stage.ToString() != record.stage ||
                !Enum.IsDefined(typeof(Stage), stage)) return Result.Invalid;
            gate = SaveVersionGate.Check(record.checkpoint, DriveCheckpoint.CurrentVersion);
            if (gate != Result.Allowed) return gate;
            return DriveCheckpoint.TryFromJson(record.checkpoint, out point)
                ? Result.Allowed : Result.Invalid;
        }

        static DeliveryLedger.Delivery Resolve(DeliveryLedger.Snapshot snapshot,
            DriveCheckpoint point, ref Stage stage)
        {
            if (!Guid.TryParse(point.tripId, out var id)) return null;
            var receipt = DeliveryReceipt.Find(snapshot, id);
            if (receipt.State == DeliveryReceipt.Status.UnknownDelivery) return null;
            if (receipt.State == DeliveryReceipt.Status.Paid) stage = Stage.Unloaded;
            else if (stage == Stage.Unloaded) return null;
            foreach (var item in snapshot.Deliveries)
                if (item.Id == id) return item;
            return null;
        }

        public Result Restore(out DriveCheckpoint checkpoint, out DeliveryFlow flow)
            => Restore(out checkpoint, out flow, out _);

        public Result Restore(out DriveCheckpoint checkpoint, out DeliveryFlow flow,
            out SaveCohort.Integrity integrity)
        {
            integrity = SaveCohort.Integrity.Unknown;
            checkpoint = null;
            flow = null;
            if (!File.Exists(path)) return Result.Missing;
            var gate = Decode(File.ReadAllText(path), out var point, out var stage, out integrity);
            if (gate != Result.Allowed) return gate;
            var entry = Resolve(ledger.Read(), point, ref stage);
            if (entry == null) return Result.Invalid;

            var restored = new DeliveryFlow(entry.Id, entry.DefinitionId);
            if (stage != Stage.AwaitingCoupling)
                restored.TryApply(entry.Id, 0, DeliveryFlow.Event.Coupled);
            if (stage == Stage.AtDock || stage == Stage.Unloaded)
                restored.TryApply(entry.Id, 1, DeliveryFlow.Event.DockReached);
            if (stage == Stage.Unloaded)
                restored.TryApply(entry.Id, 2, DeliveryFlow.Event.UnloadConfirmed);
            if (restored.Current != stage) return Result.Invalid;
            checkpoint = point;
            flow = restored;
            return Result.Allowed;
        }

        public Result AutoSave(DriveCheckpoint point, DeliveryFlow flow)
        {
            // Serialize profile writers and recheck the disk even after a successful restore.
            using var guard = new FileStream(path + ".lock", FileMode.OpenOrCreate,
                FileAccess.Write, FileShare.None);
            bool exists = File.Exists(path);
            if (exists)
            {
                var gate = Decode(File.ReadAllText(path), out _, out _, out _);
                if (gate != Result.Allowed) return gate;
            }
            if (point == null || !point.IsValid || flow == null ||
                !Guid.TryParse(point.tripId, out var id) || id != flow.DeliveryId)
                return Result.Invalid;
            var stage = flow.Current;
            var entry = Resolve(ledger.Read(), point, ref stage);
            if (entry == null || entry.DefinitionId != flow.DefinitionId) return Result.Invalid;

            var record = new Record { version = Version, checkpoint = point.ToJson(), stage = stage.ToString() };
            record.fingerprint = record.ComputeFingerprint();
            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(JsonUtility.ToJson(record));
                writer.Flush();
                stream.Flush(true);
            }
            if (exists) File.Replace(temp, path, null);
            else File.Move(temp, path);
            return Result.Allowed;
        }
    }
}
