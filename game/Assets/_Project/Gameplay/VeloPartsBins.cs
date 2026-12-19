using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsBins
    {
        public enum Status { CargoRejected, InvalidData, Infeasible, Packed }

        public readonly struct Branch
        {
            public readonly string Id;
            public readonly long Bins, Crates, FreeBins;

            internal Branch(string id, long bins, long size)
            {
                Id = id;
                Bins = bins;
                Crates = Ceiling(bins, size);
                FreeBins = (size - bins % size) % size;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Branch> Branches { get; }
            public long Crates { get; }
            public long FreeBins { get; }

            internal Plan(List<Branch> branches, long crates, long freeBins)
            {
                Branches = branches.AsReadOnly();
                Crates = crates;
                FreeBins = freeBins;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static long Ceiling(long count, long size) => 1 + (count - 1) / size;

        // A plan exists only for Packed. Stock, if supplied, is shared by all branches.
        public static (CargoFit.Verdict Verdict, Status State, Plan Result) Pack(
            CargoFit.Feature? declared, long binsPerCrate,
            IReadOnlyList<(string Code, long Capacity)> definitions,
            IReadOnlyList<(string BranchId, string Code, long Quantity)> orders,
            long? availableCrates = null)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Status.CargoRejected, null);

            if (binsPerCrate <= 0 || availableCrates < 0 || definitions == null || orders == null)
                return (verdict, Status.InvalidData, null);

            var capacities = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in definitions)
            {
                if (!ValidId(item.Code) || item.Capacity <= 0 || capacities.ContainsKey(item.Code))
                    return (verdict, Status.InvalidData, null);
                capacities.Add(item.Code, item.Capacity);
            }

            var demand = new SortedDictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
            try
            {
                foreach (var line in orders)
                {
                    if (!ValidId(line.BranchId) || !ValidId(line.Code) ||
                        !capacities.ContainsKey(line.Code) || line.Quantity <= 0)
                        return (verdict, Status.InvalidData, null);

                    if (!demand.TryGetValue(line.BranchId, out var quantities))
                        demand.Add(line.BranchId, quantities = new Dictionary<string, long>(StringComparer.Ordinal));
                    quantities.TryGetValue(line.Code, out long previous);
                    quantities[line.Code] = checked(previous + line.Quantity);
                }

                var branches = new List<Branch>();
                long crates = 0, free = 0;
                foreach (var branch in demand)
                {
                    // Round once per code, then once per branch. Neither can share spare capacity.
                    long bins = 0;
                    foreach (var part in branch.Value)
                        bins = checked(bins + Ceiling(part.Value, capacities[part.Key]));

                    var row = new Branch(branch.Key, bins, binsPerCrate);
                    branches.Add(row);
                    crates = checked(crates + row.Crates);
                    free = checked(free + row.FreeBins);
                }

                if (crates > availableCrates)
                    return (verdict, Status.Infeasible, null);
                return (verdict, Status.Packed, new Plan(branches, crates, free));
            }
            catch (OverflowException)
            {
                return (verdict, Status.InvalidData, null);
            }
        }
    }
}
