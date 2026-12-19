using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleRollCradle
    {
        public enum Reason { SharedSlot, Diameter, Length, GrossMass }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(Reason Reason, string PalletId, string SlotId, string RollId)> Violations { get; }
            public bool Feasible => Violations.Count == 0;

            internal Result(long grossG, List<(Reason, string, string, string)> violations)
            {
                GrossG = grossG;
                Violations = violations.AsReadOnly();
            }
        }

        // One pallet. Each roll names its assigned slot. Limits are inclusive.
        // Invalid data throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, Result Result) Check(
            CargoFit.Feature? declared, string palletId, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int MaxDiameterMm, int MaxLengthMm)> slots,
            IReadOnlyList<(string Id, string SlotId, int DiameterMm, int LengthMm, long MassG)> rolls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (string.IsNullOrWhiteSpace(palletId) || tareG < 0 || maxGrossG <= 0)
                throw new ArgumentException($"Invalid pallet: {palletId}");

            var limits = new Dictionary<string, (int Diameter, int Length)>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.Id) || slot.MaxDiameterMm <= 0 ||
                    slot.MaxLengthMm <= 0 || limits.ContainsKey(slot.Id))
                    throw new ArgumentException($"Invalid or duplicate slot: {slot.Id}", nameof(slots));
                limits.Add(slot.Id, (slot.MaxDiameterMm, slot.MaxLengthMm));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            long grossG = tareG;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id) ||
                    roll.DiameterMm <= 0 || roll.LengthMm <= 0 || roll.MassG <= 0)
                    throw new ArgumentException($"Invalid or duplicate roll: {roll.Id}", nameof(rolls));
                if (roll.SlotId == null || !limits.ContainsKey(roll.SlotId))
                    throw new ArgumentException($"Unknown slot {roll.SlotId} for roll {roll.Id}", nameof(rolls));
                if (!occupied.Add(roll.SlotId)) shared.Add(roll.SlotId);
                grossG = checked(grossG + roll.MassG);
            }

            var violations = new List<(Reason Reason, string PalletId, string SlotId, string RollId)>();
            foreach (var roll in rolls)
            {
                var limit = limits[roll.SlotId];
                if (shared.Contains(roll.SlotId))
                    violations.Add((Reason.SharedSlot, palletId, roll.SlotId, roll.Id));
                if (roll.DiameterMm > limit.Diameter)
                    violations.Add((Reason.Diameter, palletId, roll.SlotId, roll.Id));
                if (roll.LengthMm > limit.Length)
                    violations.Add((Reason.Length, palletId, roll.SlotId, roll.Id));
            }
            violations.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.RollId, b.RollId);
                return order != 0 ? order : a.Reason.CompareTo(b.Reason);
            });
            if (grossG > maxGrossG)
                violations.Add((Reason.GrossMass, palletId, null, null));
            return (fit.Status, new Result(grossG, violations));
        }
    }
}
