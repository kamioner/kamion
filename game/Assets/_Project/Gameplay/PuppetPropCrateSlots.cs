using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetPropCrateSlots
    {
        public enum Rule { Length, Thickness, Occupied, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(Rule Rule, string Id, string SlotId)> Violations { get; }
            public bool Fits => Violations.Count == 0;

            internal Result(long grossG, List<(Rule, string, string)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // Each row assigns one unique prop. A gross mass violation identifies the
        // crate (null SlotId). Invalid manifests throw before returning any result.
        public static (CargoFit.Verdict Status, Result Result) Check(
            CargoFit.Feature? declared, string crateId, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int LengthMm, int ThicknessMm)> slots,
            IReadOnlyList<(string Id, string SlotId, int LengthMm, int ThicknessMm, long MassG)> props)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (string.IsNullOrWhiteSpace(crateId)) throw new ArgumentException(nameof(crateId));
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (maxGrossG <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrossG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (props == null) throw new ArgumentNullException(nameof(props));

            var limits = new Dictionary<string, (int LengthMm, int ThicknessMm)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.Id) || slot.LengthMm <= 0 || slot.ThicknessMm <= 0)
                    throw new ArgumentException($"Invalid slot '{slot.Id}'", nameof(slots));
                limits.Add(slot.Id, (slot.LengthMm, slot.ThicknessMm));
            }

            var ordered = new List<(string Id, string SlotId, int LengthMm, int ThicknessMm, long MassG)>(props);
            ordered.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var violations = new List<(Rule, string, string)>();
            long gross = tareG;
            string previous = null;
            foreach (var prop in ordered)
            {
                if (string.IsNullOrWhiteSpace(prop.Id) || prop.Id == previous ||
                    prop.LengthMm <= 0 || prop.ThicknessMm <= 0 || prop.MassG <= 0)
                    throw new ArgumentException($"Invalid or duplicate prop '{prop.Id}'", nameof(props));
                previous = prop.Id;
                if (prop.SlotId == null || !limits.TryGetValue(prop.SlotId, out var slot))
                    throw new ArgumentException($"Unknown slot '{prop.SlotId}' for '{prop.Id}'", nameof(props));

                gross = checked(gross + prop.MassG);
                if (prop.LengthMm > slot.LengthMm) violations.Add((Rule.Length, prop.Id, prop.SlotId));
                if (prop.ThicknessMm > slot.ThicknessMm) violations.Add((Rule.Thickness, prop.Id, prop.SlotId));
                if (!occupied.Add(prop.SlotId)) violations.Add((Rule.Occupied, prop.Id, prop.SlotId));
            }
            if (gross > maxGrossG) violations.Add((Rule.GrossMass, crateId, null));
            return (status, new Result(gross, violations));
        }
    }
}
