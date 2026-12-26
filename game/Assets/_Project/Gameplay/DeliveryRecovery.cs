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
        public sealed class Binding
        {
            public string profile, definition, tractor, trailer, preset;
            public int grosz, leg;
            public bool offRoute;
            public int landmarksSeen; // Optional bit mask. Absent in older checkpoints = none seen.

            public bool Valid => Guid.TryParse(profile, out var id) && id != Guid.Empty &&
                !string.IsNullOrWhiteSpace(definition) && !string.IsNullOrWhiteSpace(tractor) &&
                !string.IsNullOrWhiteSpace(trailer) && !string.IsNullOrWhiteSpace(preset) &&
                grosz > 0 && leg >= 0;
        }

        [Serializable]
        sealed class Record
        {
            public int version;
            public string checkpoint;
            public string stage;
            public string binding;
            public string fingerprint;

            // The payment journal can advance independently after a crash.
            public string ComputeFingerprint() => SaveCohort.Fingerprint(stage + "\n" + checkpoint +
                (string.IsNullOrEmpty(binding) ? "" : "\n" + binding));
        }

        public DeliveryRecovery(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException(nameof(directory));
            path = Path.GetFullPath(Path.Combine(directory, FileName));
            ledger = new DeliveryLedger(Path.Combine(directory, "deliveries.bin"));
        }

        FileStream LockCheckpoint()
        {
            var guard = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            try
            {
                DeliveryFiles.Finish(path);
                return guard;
            }
            catch { guard.Dispose(); throw; }
        }

        bool HasCheckpoint => DeliveryFiles.Exists(path) || DeliveryFiles.Exists(path + ".bak");

        // Only a verified backup for this company's latest delivery can replace a damaged file.
        // Old backups may belong to a previous job on the very same route.
        Result ReadCheckpoint(Guid? profile, out DriveCheckpoint point, out Stage stage,
            out SaveCohort.Integrity integrity, out Binding terms)
        {
            point = null;
            stage = default;
            terms = null;
            integrity = SaveCohort.Integrity.Unknown;
            var gate = DeliveryFiles.Exists(path)
                ? Decode(File.ReadAllText(path), out point, out stage, out integrity, out terms)
                : Result.Missing;
            if (gate != Result.Invalid && gate != Result.Missing) return gate;
            if (!DeliveryFiles.Exists(path + ".bak")) return gate;

            var backup = Decode(File.ReadAllText(path + ".bak"), out var saved, out var savedStage,
                out var verified, out var binding);
            if (backup != Result.Allowed || verified != SaveCohort.Integrity.Verified) return Result.Invalid;
            if (Guid.TryParse(Path.GetFileName(Path.GetDirectoryName(path)), out var folder))
            {
                if (profile.HasValue && profile != folder) return Result.Invalid;
                profile = folder;
            }
            if (profile.HasValue && (binding == null || !Guid.TryParse(binding.profile, out var owner) ||
                owner != profile.Value)) return Result.Invalid;
            var snapshot = ledger.Read();
            var entry = Resolve(snapshot, saved, ref savedStage);
            if (entry == null || (binding != null && binding.definition != entry.DefinitionId))
                return Result.Invalid;
            // Inspect may have rolled back a dispatch which never published a checkpoint.
            // Only a settled checkpoint can precede those abandoned rows. Never skip a live or paid job.
            int latest = snapshot.Entries.Count - 1;
            if (snapshot.Entries[latest] != entry && binding != null &&
                (entry.Payment.HasValue || entry.IsAbandoned) &&
                DeliveryFiles.Exists(Path.Combine(Path.GetDirectoryName(path), "dispatch.active")))
                while (latest >= 0 && snapshot.Entries[latest] != entry && snapshot.Entries[latest].IsAbandoned)
                    latest--;
            if (latest < 0 || snapshot.Entries[latest] != entry) return Result.Invalid;

            DeliveryFiles.Repair(path);
            point = saved;
            stage = savedStage;
            terms = binding;
            integrity = verified;
            return Result.Allowed;
        }

        static Result Decode(string json, out DriveCheckpoint point, out Stage stage,
            out SaveCohort.Integrity integrity, out Binding binding)
        {
            binding = null;
            integrity = SaveCohort.Integrity.Unknown;
            point = null;
            stage = default;
            var gate = SaveVersionGate.Check(json, Version);
            if (gate != Result.Allowed) return gate;
            var header = Game.Core.Settings.UserJson.ReadObjectOrNull(json);
            if (header == null || !header.TryGetValue("stage", out var name) || !(name is string) ||
                !header.TryGetValue("checkpoint", out var payload) || !(payload is string) ||
                (header.TryGetValue("binding", out var data) && !(data is string)) ||
                (header.TryGetValue("fingerprint", out var hash) && !(hash is string))) return Result.Invalid;
            var record = JsonUtility.FromJson<Record>(json);
            if (!header.ContainsKey(nameof(Record.fingerprint)))
                integrity = SaveCohort.Integrity.LegacyWithoutFingerprint;
            else if (record.fingerprint != record.ComputeFingerprint())
            {
                integrity = SaveCohort.Integrity.Mismatch;
                return Result.Invalid;
            }
            else integrity = SaveCohort.Integrity.Verified;
            if (!string.IsNullOrEmpty(record.binding))
            {
                var fields = Game.Core.Settings.UserJson.ReadObjectOrNull(record.binding);
                if (integrity != SaveCohort.Integrity.Verified || fields == null ||
                    !fields.TryGetValue(nameof(Binding.leg), out var leg) || !(leg is double index) ||
                    index < 0 || index > int.MaxValue || index != Math.Truncate(index) ||
                    !fields.TryGetValue(nameof(Binding.grosz), out var price) || !(price is double amount) ||
                    amount <= 0 || amount > int.MaxValue || amount != Math.Truncate(amount)) return Result.Invalid;
                binding = JsonUtility.FromJson<Binding>(record.binding);
                if (binding == null || !binding.Valid) return Result.Invalid;
            }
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
            else if (receipt.State == DeliveryReceipt.Status.Abandoned) stage = Stage.Abandoned;
            else if (stage == Stage.Unloaded || stage == Stage.Abandoned) return null;
            foreach (var item in snapshot.Deliveries)
                if (item.Id == id) return item;
            return null;
        }

        public Result Restore(out DriveCheckpoint checkpoint, out DeliveryFlow flow)
            => Restore(out checkpoint, out flow, out _);

        public Result Restore(out DriveCheckpoint checkpoint, out DeliveryFlow flow,
            out SaveCohort.Integrity integrity)
            => Restore(out checkpoint, out flow, out integrity, out _);

        public Result Restore(out DriveCheckpoint checkpoint, out DeliveryFlow flow,
            out SaveCohort.Integrity integrity, out Binding binding)
        {
            if (!Directory.Exists(Path.GetDirectoryName(path)))
            {
                checkpoint = null;
                flow = null;
                binding = null;
                integrity = SaveCohort.Integrity.Unknown;
                return Result.Missing;
            }
            using var guard = LockCheckpoint();
            return RestoreCore(null, null, out checkpoint, out flow, out integrity, out binding);
        }

        Result RestoreCore(Guid? profile, DeliveryLedger.Snapshot snapshot, out DriveCheckpoint checkpoint, out DeliveryFlow flow,
            out SaveCohort.Integrity integrity, out Binding binding)
        {
            binding = null;
            integrity = SaveCohort.Integrity.Unknown;
            checkpoint = null;
            flow = null;
            var gate = ReadCheckpoint(profile, out var point, out var stage, out integrity, out var saved);
            if (gate != Result.Allowed) return gate;
            var entry = Resolve(snapshot ?? ledger.Read(), point, ref stage);
            if (entry == null || (saved != null && saved.definition != entry.DefinitionId)) return Result.Invalid;

            var restored = new DeliveryFlow(entry.Id, entry.DefinitionId, entry.BonusGrosz);
            if (stage == Stage.Abandoned)
                restored.TryApply(entry.Id, 0, DeliveryFlow.Event.Abandoned);
            else
            {
                if (stage != Stage.AwaitingCoupling)
                    restored.TryApply(entry.Id, 0, DeliveryFlow.Event.Coupled);
                if (stage == Stage.AtDock || stage == Stage.Unloaded)
                    restored.TryApply(entry.Id, 1, DeliveryFlow.Event.DockReached);
                if (stage == Stage.Unloaded)
                    restored.TryApply(entry.Id, 2, DeliveryFlow.Event.UnloadConfirmed);
            }
            if (restored.Current != stage) return Result.Invalid;
            binding = saved;
            checkpoint = point;
            flow = restored;
            return Result.Allowed;
        }

        // Missing means a genuinely new company. Never infer terms from an unpaid ledger row.
        public Result Inspect(Guid profile, out DriveCheckpoint point, out DeliveryFlow flow, out Binding terms)
            => Inspect(profile, out point, out flow, out terms, null);

        internal Result Inspect(Guid profile, out DriveCheckpoint point, out DeliveryFlow flow, out Binding terms,
            FileStream dispatchLock)
        {
            point = null;
            flow = null;
            terms = null;
            if (profile == Guid.Empty) return Result.Invalid;
            var result = InspectCore(profile, out point, out flow, out terms, false);
            if (result != Result.Invalid) return result;
            var directory = Path.GetDirectoryName(path);
            if (!Guid.TryParse(Path.GetFileName(directory), out var owner) || owner != profile ||
                (File.Exists(path) && !File.Exists(Path.Combine(directory, "dispatch.active")))) return result;
            // Never undo a writer between Accept and its first checkpoint. Re-read under its lock.
            // Confirm already holds this exclusive lock across inspection, acceptance and first save.
            string lockPath = Path.Combine(directory, "dispatch.lock");
            if (dispatchLock != null && (!dispatchLock.CanWrite || dispatchLock.Name != lockPath))
                return Result.Invalid;
            using var guard = dispatchLock != null ? null : new FileStream(lockPath,
                FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            bool marked = File.Exists(Path.Combine(directory, "dispatch.active"));
            return InspectCore(profile, out point, out flow, out terms, marked || !File.Exists(path));
        }

        Result InspectCore(Guid profile, out DriveCheckpoint point, out DeliveryFlow flow, out Binding terms, bool repair)
        {
            point = null;
            flow = null;
            terms = null;
            using var guard = LockCheckpoint();
            bool exists = HasCheckpoint;
            DeliveryLedger.Snapshot snapshot;
            try { snapshot = ledger.Read(); }
            catch (FileNotFoundException) { return exists ? Result.Invalid : Result.Missing; }
            var entries = snapshot.Deliveries;
            // Abandoned dispatches may have crashed before ever owning a checkpoint. Paid entries
            // without one come from builds before the checkpoint (12-14..12-20) and leave nothing open.
            int last = entries.Count - 1;
            if (!exists)
            {
                while (last >= 0 && (entries[last].IsAbandoned || entries[last].Payment.HasValue)) last--;
                if (last < 0) return Result.Missing;
                if (repair && !File.Exists(Path.Combine(Path.GetDirectoryName(path), "dispatch.active")))
                {
                    ledger.AbandonPending();
                    return Result.Missing;
                }
                if (!repair || last != entries.Count - 1) return Result.Invalid;
                for (int i = 0; i < last; i++)
                    if (!entries[i].IsAbandoned && !entries[i].Payment.HasValue) return Result.Invalid;
                return ledger.Abandon(entries[last].Id) == DeliveryLedger.Result.Abandoned
                    ? Result.Missing : Result.Invalid;
            }
            var gate = RestoreCore(profile, snapshot, out var saved, out var trip, out _, out var binding);
            if (gate != Result.Allowed) return gate == Result.Missing ? Result.Invalid : gate;
            if (binding == null || !Guid.TryParse(binding.profile, out var owner) || owner != profile ||
                last < 0) return Result.Invalid;
            bool orphan = entries[last].Id != trip.DeliveryId && !entries[last].Payment.HasValue && !entries[last].IsAbandoned;
            int previous = orphan ? last - 1 : last;
            while (previous >= 0 && entries[previous].Id != trip.DeliveryId && entries[previous].IsAbandoned) previous--;
            if (previous < 0 || entries[previous].Id != trip.DeliveryId) return Result.Invalid;
            for (int i = 0; i < previous; i++)
                if (!entries[i].Payment.HasValue && !entries[i].IsAbandoned) return Result.Invalid;
            if (orphan && (!repair || (trip.Current != Stage.Unloaded && trip.Current != Stage.Abandoned) ||
                ledger.Abandon(entries[last].Id) != DeliveryLedger.Result.Abandoned)) return Result.Invalid;
            point = saved;
            flow = trip;
            terms = binding;
            return Result.Allowed;
        }

        public Result AutoSave(DriveCheckpoint point, DeliveryFlow flow, Binding binding = null)
        {
            // Serialize profile writers and recheck the disk even after a successful restore.
            using var guard = LockCheckpoint();
            bool exists = HasCheckpoint;
            if (exists)
            {
                Guid? owner = Guid.TryParse(binding?.profile, out var profile) ? profile : (Guid?)null;
                var gate = ReadCheckpoint(owner, out var previous, out _, out _, out var prior);
                if (gate != Result.Allowed) return gate;
                if (prior != null && (binding == null || prior.profile != binding.profile ||
                    (Guid.TryParse(previous.tripId, out var priorId) && priorId == flow?.DeliveryId && (prior.definition != binding.definition ||
                    prior.grosz != binding.grosz || prior.preset != binding.preset ||
                    prior.tractor != binding.tractor || prior.trailer != binding.trailer)))) return Result.Invalid;
            }
            if (point == null || !point.IsValid || flow == null ||
                !Guid.TryParse(point.tripId, out var id) || id != flow.DeliveryId)
                return Result.Invalid;
            var stage = flow.Current;
            var snapshot = ledger.Read();
            var entries = snapshot.Deliveries;
            if (binding != null && (entries.Count == 0 || entries[entries.Count - 1].Id != id))
                return Result.Invalid;
            var entry = Resolve(snapshot, point, ref stage);
            if (entry == null || entry.DefinitionId != flow.DefinitionId) return Result.Invalid;

            if (binding != null && (!binding.Valid || binding.definition != flow.DefinitionId))
                return Result.Invalid;
            var record = new Record { binding = binding == null ? "" : JsonUtility.ToJson(binding), version = Version, checkpoint = point.ToJson(), stage = stage.ToString() };
            record.fingerprint = record.ComputeFingerprint();
            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                DeliveryFiles.At(path, DeliveryFiles.Step.Writing);
                writer.Write(JsonUtility.ToJson(record));
                writer.Flush();
                stream.Flush(true);
            }
            if (binding != null) DeliveryFiles.Commit(path);
            else if (exists) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
            return Result.Allowed;
        }
    }
}
