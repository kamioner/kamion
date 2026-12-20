using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingRingCaseSlots
    {
        public enum Issue { Length, Width, SharedSlot, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(Issue Kind, string PalletId, string CaseId, string SlotId)> Violations { get; }
            public bool Fits => Violations.Count == 0;

            internal Result(long grossG, List<(Issue, string, string, string)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // Each case specifies its assigned slot and fixed orientation.
        // Malformed input throws. A valid but infeasible plan returns all violations.
        public static (CargoFit.Verdict Status, Result Plan) Check(
            CargoFit.Feature? declared, string palletId, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int LengthMm, int WidthMm)> slots,
            IReadOnlyList<(string Id, string SlotId, int LengthMm, int WidthMm, long MassG)> cases)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (string.IsNullOrWhiteSpace(palletId)) throw new ArgumentException(nameof(palletId));
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (maxGrossG <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrossG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (cases == null) throw new ArgumentNullException(nameof(cases));

            var sizes = new Dictionary<string, (int LengthMm, int WidthMm)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.Id) || slot.LengthMm <= 0 || slot.WidthMm <= 0)
                    throw new ArgumentException($"Invalid slot '{slot.Id}'", nameof(slots));
                sizes.Add(slot.Id, (slot.LengthMm, slot.WidthMm));
            }

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var ordered = new SortedDictionary<string, (string SlotId, int LengthMm, int WidthMm)>(
                StringComparer.Ordinal);
            long grossG = tareG;
            foreach (var item in cases)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.SlotId) ||
                    !sizes.ContainsKey(item.SlotId) || item.LengthMm <= 0 || item.WidthMm <= 0 || item.MassG <= 0)
                    throw new ArgumentException($"Invalid case '{item.Id}' or slot '{item.SlotId}'", nameof(cases));
                ordered.Add(item.Id, (item.SlotId, item.LengthMm, item.WidthMm));
                counts.TryGetValue(item.SlotId, out int count);
                counts[item.SlotId] = checked(count + 1);
                grossG = checked(grossG + item.MassG);
            }

            var violations = new List<(Issue, string, string, string)>();
            foreach (var entry in ordered)
            {
                var item = entry.Value;
                var slot = sizes[item.SlotId];
                if (item.LengthMm > slot.LengthMm)
                    violations.Add((Issue.Length, palletId, entry.Key, item.SlotId));
                if (item.WidthMm > slot.WidthMm)
                    violations.Add((Issue.Width, palletId, entry.Key, item.SlotId));
                if (counts[item.SlotId] > 1)
                    violations.Add((Issue.SharedSlot, palletId, entry.Key, item.SlotId));
            }
            if (grossG > maxGrossG)
                violations.Add((Issue.GrossMass, palletId, null, null));
            return (status, new Result(grossG, violations));
        }
    }
}
