using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishTackleSlots
    {
        public readonly struct Slot
        {
            public readonly string Id;
            public readonly int LengthMm, WidthMm;

            public Slot(string id, int lengthMm, int widthMm)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
            }
        }

        public readonly struct Box
        {
            public readonly string Id, SlotId;
            public readonly int LengthMm, WidthMm;
            public readonly long NetG, TareG;

            public Box(string id, string slotId, int lengthMm, int widthMm, long netG, long tareG)
            {
                Id = id;
                SlotId = slotId;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                NetG = netG;
                TareG = tareG;
            }
        }

        public enum Violation { SharedSlot, Length, Width, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(string PalletId, string SlotId, string BoxId, Violation Kind)> Violations { get; }
            public bool Fits => Violations.Count == 0;

            internal Result(long grossG, List<(string, string, string, Violation)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // Invalid input throws. A valid but infeasible assignment returns all conflicts.
        // Fixed orientation, one box per slot. The mass limit applies to the whole pallet.
        public static (CargoFit.Verdict Status, Result Result) Check(
            CargoFit.Feature? declared, string palletId, long palletTareG, long limitG,
            IReadOnlyList<Slot> slots, IReadOnlyList<Box> boxes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (string.IsNullOrWhiteSpace(palletId)) throw new ArgumentException(nameof(palletId));
            if (palletTareG < 0) throw new ArgumentOutOfRangeException(nameof(palletTareG));
            if (limitG <= 0) throw new ArgumentOutOfRangeException(nameof(limitG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (boxes == null) throw new ArgumentNullException(nameof(boxes));

            var bySlot = new Dictionary<string, Slot>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.Id) || slot.LengthMm <= 0 || slot.WidthMm <= 0 ||
                    bySlot.ContainsKey(slot.Id))
                    throw new ArgumentException($"Invalid or duplicate slot '{slot.Id}'", nameof(slots));
                bySlot.Add(slot.Id, slot);
            }

            var byBox = new SortedDictionary<string, Box>(StringComparer.Ordinal);
            var occupancy = new Dictionary<string, int>(StringComparer.Ordinal);
            long gross = palletTareG;
            foreach (var box in boxes)
            {
                if (string.IsNullOrWhiteSpace(box.Id) || byBox.ContainsKey(box.Id) ||
                    string.IsNullOrWhiteSpace(box.SlotId) || !bySlot.ContainsKey(box.SlotId) ||
                    box.LengthMm <= 0 || box.WidthMm <= 0 || box.NetG < 0 || box.TareG < 0)
                    throw new ArgumentException($"Invalid box '{box.Id}' or slot '{box.SlotId}'", nameof(boxes));

                byBox.Add(box.Id, box);
                occupancy.TryGetValue(box.SlotId, out int count);
                occupancy[box.SlotId] = checked(count + 1);
                gross = checked(gross + box.NetG + box.TareG);
            }

            var issues = new List<(string, string, string, Violation)>();
            foreach (var box in byBox.Values)
            {
                var slot = bySlot[box.SlotId];
                if (occupancy[slot.Id] > 1) issues.Add((palletId, slot.Id, box.Id, Violation.SharedSlot));
                if (box.LengthMm > slot.LengthMm) issues.Add((palletId, slot.Id, box.Id, Violation.Length));
                if (box.WidthMm > slot.WidthMm) issues.Add((palletId, slot.Id, box.Id, Violation.Width));
            }
            if (gross > limitG) issues.Add((palletId, null, null, Violation.GrossMass));
            return (status, new Result(gross, issues));
        }
    }
}
