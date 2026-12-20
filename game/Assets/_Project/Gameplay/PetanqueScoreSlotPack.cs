using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueScoreSlotPack
    {
        public enum Kind { Scoreboard, ChalkCase }
        public enum Fault { SharedSlot, Length, Thickness, GrossMass }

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

        public readonly struct Placement
        {
            public readonly string ItemId, SlotId;
            public readonly Kind ItemKind;
            public readonly int LengthMm, ThicknessMm;
            public readonly long MassG;

            public Placement(string itemId, Kind kind, string slotId, int lengthMm, int thicknessMm, long massG)
            {
                ItemId = itemId;
                ItemKind = kind;
                SlotId = slotId;
                LengthMm = lengthMm;
                ThicknessMm = thicknessMm;
                MassG = massG;
            }
        }

        public sealed class Result
        {
            public long GrossMassG { get; }
            // GrossMass identifies the pallet alone. Other faults identify each affected placement.
            public IReadOnlyList<(Fault Reason, string PalletId, string SlotId, string ItemId)> Violations { get; }
            public bool Fits => Violations.Count == 0;

            internal Result(long grossMassG, List<(Fault, string, string, string)> violations)
            {
                GrossMassG = grossMassG;
                Violations = violations.AsReadOnly();
            }
        }

        // Each slot holds one item. Malformed declarations throw ArgumentException,
        // and a gross mass outside Int64 throws OverflowException.
        public static (CargoFit.Verdict Status, Result Pack) Check(CargoFit.Feature? declared,
            string palletId, long tareG, long limitG, IReadOnlyList<Slot> slots,
            IReadOnlyList<Placement> placements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(palletId)) throw new ArgumentException(nameof(palletId));
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (limitG <= 0) throw new ArgumentOutOfRangeException(nameof(limitG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (placements == null) throw new ArgumentNullException(nameof(placements));

            var byId = new Dictionary<string, Slot>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.Id) || slot.LengthMm <= 0 || slot.ThicknessMm <= 0)
                    throw new ArgumentException($"Invalid slot '{slot.Id}'", nameof(slots));
                byId.Add(slot.Id, slot);
            }

            var items = new SortedDictionary<string, Placement>(StringComparer.Ordinal);
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            long gross = tareG;
            foreach (var item in placements)
            {
                if (string.IsNullOrWhiteSpace(item.ItemId) || item.SlotId == null ||
                    !byId.ContainsKey(item.SlotId) || item.LengthMm <= 0 || item.ThicknessMm <= 0 ||
                    item.MassG <= 0 || (item.ItemKind != Kind.Scoreboard && item.ItemKind != Kind.ChalkCase))
                    throw new ArgumentException($"Invalid placement '{item.ItemId}' in '{item.SlotId}'", nameof(placements));
                items.Add(item.ItemId, item);
                if (!occupied.Add(item.SlotId)) shared.Add(item.SlotId);
                gross = checked(gross + item.MassG);
            }

            var faults = new List<(Fault, string, string, string)>();
            foreach (var item in items.Values)
            {
                var slot = byId[item.SlotId];
                if (shared.Contains(slot.Id)) faults.Add((Fault.SharedSlot, palletId, slot.Id, item.ItemId));
                if (item.LengthMm > slot.LengthMm) faults.Add((Fault.Length, palletId, slot.Id, item.ItemId));
                if (item.ThicknessMm > slot.ThicknessMm) faults.Add((Fault.Thickness, palletId, slot.Id, item.ItemId));
            }
            if (gross > limitG) faults.Add((Fault.GrossMass, palletId, null, null));
            return (fit.Status, new Result(gross, faults));
        }
    }
}
