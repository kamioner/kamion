using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsCaseSlotPack
    {
        public readonly struct Slot
        {
            public readonly string Id;
            public readonly int LengthMm, ThicknessMm;

            public Slot(string id, int lengthMm, int thicknessMm)
            {
                Id = id;
                LengthMm = lengthMm;
                ThicknessMm = thicknessMm;
            }
        }

        public readonly struct Case
        {
            public readonly string Id, SlotId;
            public readonly int LengthMm, ThicknessMm;
            public readonly long MassG;

            public Case(string id, string slotId, int lengthMm, int thicknessMm, long massG)
            {
                Id = id;
                SlotId = slotId;
                LengthMm = lengthMm;
                ThicknessMm = thicknessMm;
                MassG = massG;
            }
        }

        public enum Reason { SharedSlot, Length, Thickness, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(Reason Reason, string PalletId, string CaseId, string SlotId)> Violations { get; }
            public bool Feasible => Violations.Count == 0;

            internal Result(long grossG, List<(Reason, string, string, string)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // Invalid manifests throw ArgumentException. A valid but infeasible plan retains all
        // violations. GrossMass applies to the pallet alone (null case and slot IDs).
        public static (CargoFit.Verdict Status, Result Pack) Check(CargoFit.Feature? declared,
            string palletId, long tareG, long limitG, IReadOnlyList<Slot> slots, IReadOnlyList<Case> cases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(palletId)) throw new ArgumentException(nameof(palletId));
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (limitG <= 0) throw new ArgumentOutOfRangeException(nameof(limitG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (cases == null) throw new ArgumentNullException(nameof(cases));

            var byId = new Dictionary<string, Slot>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.Id) || slot.LengthMm <= 0 || slot.ThicknessMm <= 0 ||
                    !byId.TryAdd(slot.Id, slot))
                    throw new ArgumentException($"Invalid or duplicate slot '{slot.Id}'.", nameof(slots));
            }

            var ordered = new SortedDictionary<string, Case>(StringComparer.Ordinal);
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            long gross = tareG;
            foreach (var item in cases)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.SlotId) ||
                    !byId.ContainsKey(item.SlotId) || item.LengthMm <= 0 || item.ThicknessMm <= 0 ||
                    item.MassG <= 0 || ordered.ContainsKey(item.Id))
                    throw new ArgumentException($"Invalid case '{item.Id}' or slot '{item.SlotId}'.", nameof(cases));
                if (item.MassG > long.MaxValue - gross)
                    throw new ArgumentOutOfRangeException(nameof(cases), "Gross mass exceeds Int64.");
                gross += item.MassG;
                ordered.Add(item.Id, item);
                if (!occupied.Add(item.SlotId)) shared.Add(item.SlotId);
            }

            var violations = new List<(Reason, string, string, string)>();
            foreach (var item in ordered.Values)
            {
                var slot = byId[item.SlotId];
                if (shared.Contains(slot.Id)) violations.Add((Reason.SharedSlot, palletId, item.Id, slot.Id));
                if (item.LengthMm > slot.LengthMm) violations.Add((Reason.Length, palletId, item.Id, slot.Id));
                if (item.ThicknessMm > slot.ThicknessMm) violations.Add((Reason.Thickness, palletId, item.Id, slot.Id));
            }
            if (gross > limitG) violations.Add((Reason.GrossMass, palletId, null, null));
            return (fit.Status, new Result(gross, violations));
        }
    }
}
