using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArcheryGuardSlots
    {
        public enum Kind { ForearmGuard, FingerTab }
        public enum Issue { SharedSlot, Length, Thickness, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(Issue Reason, string PalletId, string GuardId, string SlotId)> Violations { get; }
            public bool Fits => Violations.Count == 0;

            internal Result(long grossG, List<(Issue, string, string, string)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // Each row assigns one piece. A shared slot implicates every occupant.
        // GrossMass applies to the whole pallet, so GuardId and SlotId are null.
        public static (CargoFit.Verdict Status, Result Report) Check(
            CargoFit.Feature? declared, string palletId, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int LengthMm, int ThicknessMm)> slots,
            IReadOnlyList<(string Id, Kind Type, string SlotId, int LengthMm, int ThicknessMm, long MassG)> guards)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            ValidateId(palletId);
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (maxGrossG <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrossG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (guards == null) throw new ArgumentNullException(nameof(guards));

            var limits = new Dictionary<string, (int LengthMm, int ThicknessMm)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                ValidateId(slot.Id);
                ValidateSize(slot.LengthMm, slot.ThicknessMm, slot.Id);
                limits.Add(slot.Id, (slot.LengthMm, slot.ThicknessMm));
            }

            var order = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            long gross = tareG;
            for (int i = 0; i < guards.Count; i++)
            {
                var guard = guards[i];
                ValidateId(guard.Id);
                ValidateId(guard.SlotId);
                order.Add(guard.Id, i);
                if (!limits.ContainsKey(guard.SlotId))
                    throw new ArgumentException($"Unknown slot {guard.SlotId} for {guard.Id}", nameof(guards));
                if (guard.Type != Kind.ForearmGuard && guard.Type != Kind.FingerTab)
                    throw new ArgumentOutOfRangeException(nameof(guards), guard.Id);
                ValidateSize(guard.LengthMm, guard.ThicknessMm, guard.Id);
                if (guard.MassG <= 0) throw new ArgumentOutOfRangeException(nameof(guards), guard.Id);
                gross = checked(gross + guard.MassG);
                if (!occupied.Add(guard.SlotId)) shared.Add(guard.SlotId);
            }

            var issues = new List<(Issue, string, string, string)>();
            foreach (int index in order.Values)
            {
                var guard = guards[index];
                var slot = limits[guard.SlotId];
                if (shared.Contains(guard.SlotId))
                    issues.Add((Issue.SharedSlot, palletId, guard.Id, guard.SlotId));
                if (guard.LengthMm > slot.LengthMm)
                    issues.Add((Issue.Length, palletId, guard.Id, guard.SlotId));
                if (guard.ThicknessMm > slot.ThicknessMm)
                    issues.Add((Issue.Thickness, palletId, guard.Id, guard.SlotId));
            }
            if (gross > maxGrossG) issues.Add((Issue.GrossMass, palletId, null, null));
            return (status, new Result(gross, issues));
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", nameof(id));
        }

        private static void ValidateSize(int lengthMm, int thicknessMm, string id)
        {
            if (lengthMm <= 0 || thicknessMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(id), $"Invalid dimensions for {id}");
        }
    }
}
