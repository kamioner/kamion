using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoPadCrateSlots
    {
        public enum Kind { Pad, FoamWedge }
        public enum Reason { Length, Thickness, SharedSlot, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(Reason Reason, string Id, string SlotId)> Violations { get; }
            public bool Feasible => Violations.Count == 0;

            internal Result(long grossG, List<(Reason, string, string)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // One item per slot. GrossMass identifies the pallet and has no slot.
        // Malformed scenarios throw ArgumentException, unrepresentable totals OverflowException.
        public static (CargoFit.Verdict Status, Result Value) Check(
            CargoFit.Feature? declared, string palletId, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int MaxLengthMm, int MaxThicknessMm)> slots,
            IReadOnlyList<(string Id, Kind Kind, string SlotId, int LengthMm, int ThicknessMm, long MassG)> items)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            RequireId(palletId);
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (maxGrossG <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrossG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (items == null) throw new ArgumentNullException(nameof(items));

            var limits = new Dictionary<string, (int Length, int Thickness)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                RequireId(slot.Id);
                if (slot.MaxLengthMm <= 0 || slot.MaxThicknessMm <= 0)
                    throw new ArgumentException($"Invalid slot dimensions: {slot.Id}", nameof(slots));
                limits.Add(slot.Id, (slot.MaxLengthMm, slot.MaxThicknessMm));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            long grossG = tareG;
            foreach (var item in items)
            {
                RequireId(item.Id);
                RequireId(item.SlotId);
                if (!ids.Add(item.Id) || (item.Kind != Kind.Pad && item.Kind != Kind.FoamWedge)
                    || item.LengthMm <= 0 || item.ThicknessMm <= 0 || item.MassG <= 0)
                    throw new ArgumentException($"Invalid or duplicate item: {item.Id}", nameof(items));
                if (!limits.ContainsKey(item.SlotId))
                    throw new ArgumentException($"Unknown slot {item.SlotId} for {item.Id}", nameof(items));
                if (!occupied.Add(item.SlotId)) shared.Add(item.SlotId);
                grossG = checked(grossG + item.MassG);
            }

            var violations = new List<(Reason Reason, string Id, string SlotId)>();
            foreach (var item in items)
            {
                var limit = limits[item.SlotId];
                if (item.LengthMm > limit.Length)
                    violations.Add((Reason.Length, item.Id, item.SlotId));
                if (item.ThicknessMm > limit.Thickness)
                    violations.Add((Reason.Thickness, item.Id, item.SlotId));
                if (shared.Contains(item.SlotId))
                    violations.Add((Reason.SharedSlot, item.Id, item.SlotId));
            }
            if (grossG > maxGrossG) violations.Add((Reason.GrossMass, palletId, null));
            violations.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.Id, b.Id);
                return order != 0 ? order : a.Reason.CompareTo(b.Reason);
            });
            return (status, new Result(grossG, violations));
        }

        private static void RequireId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", nameof(id));
        }
    }
}
