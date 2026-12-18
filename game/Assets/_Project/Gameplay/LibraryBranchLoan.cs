using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryBranchLoan
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Fulfilled, Shortage }

        // One stock snapshot for one title. A null shortage means no calculation was made.
        public static (Outcome Status, IReadOnlyList<(string Id, long Quantity)> Pickups, long? Shortage)
            Plan(CargoFit.Feature? declared, string titleId, long requested,
                IReadOnlyList<(string Id, long Stock, long Minimum, long Blocked)> branches)
        {
            var empty = Array.Empty<(string Id, long Quantity)>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, empty, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, empty, null);
            if (string.IsNullOrWhiteSpace(titleId) || requested < 0 || branches == null)
                return (Outcome.InvalidData, empty, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var pickups = new List<(string Id, long Quantity)>();
            foreach (var branch in branches)
            {
                if (string.IsNullOrWhiteSpace(branch.Id) || !ids.Add(branch.Id) ||
                    branch.Stock < 0 || branch.Minimum < 0 || branch.Blocked < 0)
                    return (Outcome.InvalidData, empty, null);

                // Avoid adding reserves or summing stock across branches, even at long.MaxValue.
                long free = branch.Stock - branch.Minimum;
                if (free > branch.Blocked)
                    pickups.Add((branch.Id, free - branch.Blocked));
            }

            pickups.Sort((a, b) =>
            {
                int order = b.Quantity.CompareTo(a.Quantity);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });

            long remaining = requested;
            int used = 0;
            while (remaining > 0 && used < pickups.Count)
            {
                var pickup = pickups[used];
                long take = Math.Min(remaining, pickup.Quantity);
                pickups[used++] = (pickup.Id, take);
                remaining -= take;
            }
            pickups.RemoveRange(used, pickups.Count - used);
            return (remaining == 0 ? Outcome.Fulfilled : Outcome.Shortage, pickups.AsReadOnly(), remaining);
        }
    }
}
