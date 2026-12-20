using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassPercussionSlots
    {
        public enum Kind { Drum, Snare, Cymbal }
        public enum Reason { SharedSlot, Diameter, Height, GrossMass }

        public sealed class Report
        {
            public string PalletId { get; }
            public long GrossG { get; }
            public IReadOnlyList<(string InstrumentId, string SlotId, Reason Cause)> Violations { get; }
            public bool Feasible => Violations.Count == 0;

            internal Report(string palletId, long grossG, List<(string, string, Reason)> violations)
            {
                PalletId = palletId;
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // One row per instrument. A shared slot implicates every occupant.
        // GrossMass applies to Report.PalletId, so both local IDs are null.
        // Invalid data throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, string palletId, long tareG, long limitG,
            IReadOnlyList<(string Id, int DiameterMm, int HeightMm)> slots,
            IReadOnlyList<(string Id, Kind Type, int DiameterMm, int HeightMm, long MassG, string SlotId)> instruments)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            ValidateId(palletId);
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (limitG <= 0) throw new ArgumentOutOfRangeException(nameof(limitG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (instruments == null) throw new ArgumentNullException(nameof(instruments));

            var sizes = new Dictionary<string, (int Diameter, int Height)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                ValidateId(slot.Id);
                if (slot.DiameterMm <= 0 || slot.HeightMm <= 0)
                    throw new ArgumentException($"Invalid slot dimensions: {slot.Id}", nameof(slots));
                sizes.Add(slot.Id, (slot.DiameterMm, slot.HeightMm));
            }

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var ordered = new SortedDictionary<string, (string SlotId, int Diameter, int Height)>(StringComparer.Ordinal);
            long gross = tareG;
            foreach (var item in instruments)
            {
                ValidateId(item.Id);
                ValidateId(item.SlotId);
                if (!sizes.ContainsKey(item.SlotId))
                    throw new ArgumentException($"Unknown slot {item.SlotId} for {item.Id}", nameof(instruments));
                if (!Enum.IsDefined(typeof(Kind), item.Type) ||
                    item.DiameterMm <= 0 || item.HeightMm <= 0 || item.MassG <= 0)
                    throw new ArgumentException($"Invalid instrument: {item.Id}", nameof(instruments));

                ordered.Add(item.Id, (item.SlotId, item.DiameterMm, item.HeightMm));
                counts.TryGetValue(item.SlotId, out int occupied);
                counts[item.SlotId] = checked(occupied + 1);
                gross = checked(gross + item.MassG);
            }

            var violations = new List<(string, string, Reason)>();
            foreach (var pair in ordered)
            {
                var item = pair.Value;
                var size = sizes[item.SlotId];
                if (counts[item.SlotId] > 1) violations.Add((pair.Key, item.SlotId, Reason.SharedSlot));
                if (item.Diameter > size.Diameter) violations.Add((pair.Key, item.SlotId, Reason.Diameter));
                if (item.Height > size.Height) violations.Add((pair.Key, item.SlotId, Reason.Height));
            }
            if (gross > limitG) violations.Add((null, null, Reason.GrossMass));
            return (status, new Report(palletId, gross, violations));
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty ID without surrounding whitespace.", nameof(id));
        }
    }
}
