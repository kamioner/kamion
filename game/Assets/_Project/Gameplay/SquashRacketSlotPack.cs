using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashRacketSlotPack
    {
        public enum Violation { SharedSlot, Length, HeadWidth, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(string Id, string SlotId, Violation Kind)> Violations { get; }
            public bool Fits => Violations.Count == 0;

            internal Result(long grossG, List<(string, string, Violation)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // One row per racket. Unused slots are allowed. GrossMass identifies the crate
        // (no slot). Invalid declarations throw only after the pallet capability check.
        public static (CargoFit.Verdict Status, Result Packing) Check(
            CargoFit.Feature? declared, string crateId, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int LengthMm, int WidthMm)> slots,
            IReadOnlyList<(string Id, string SlotId, int LengthMm, int HeadWidthMm, long MassG)> rackets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            RequireId(crateId, nameof(crateId));
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (maxGrossG <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrossG));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (rackets == null) throw new ArgumentNullException(nameof(rackets));

            var sizes = new Dictionary<string, (int LengthMm, int WidthMm)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                RequireId(slot.Id, nameof(slots));
                if (slot.LengthMm <= 0 || slot.WidthMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(slots), slot.Id);
                sizes.Add(slot.Id, (slot.LengthMm, slot.WidthMm));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            long gross = tareG;
            foreach (var racket in rackets)
            {
                RequireId(racket.Id, nameof(rackets));
                RequireId(racket.SlotId, nameof(rackets));
                if (!ids.Add(racket.Id))
                    throw new ArgumentException("Duplicate racket: " + racket.Id, nameof(rackets));
                if (!sizes.ContainsKey(racket.SlotId))
                    throw new ArgumentException("Unknown slot: " + racket.SlotId, nameof(rackets));
                if (racket.LengthMm <= 0 || racket.HeadWidthMm <= 0 || racket.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(rackets), racket.Id);
                if (!occupied.Add(racket.SlotId)) shared.Add(racket.SlotId);
                gross = checked(gross + racket.MassG);
            }

            var issues = new List<(string Id, string SlotId, Violation Kind)>();
            foreach (var racket in rackets)
            {
                var size = sizes[racket.SlotId];
                if (shared.Contains(racket.SlotId))
                    issues.Add((racket.Id, racket.SlotId, Violation.SharedSlot));
                if (racket.LengthMm > size.LengthMm)
                    issues.Add((racket.Id, racket.SlotId, Violation.Length));
                if (racket.HeadWidthMm > size.WidthMm)
                    issues.Add((racket.Id, racket.SlotId, Violation.HeadWidth));
            }
            if (gross > maxGrossG)
                issues.Add((crateId, null, Violation.GrossMass));

            issues.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.Id, b.Id);
                return cmp != 0 ? cmp : a.Kind.CompareTo(b.Kind);
            });
            return (status, new Result(gross, issues));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Missing ID", parameter);
        }
    }
}
