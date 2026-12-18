using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritCoverage
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoAllocation, Allocated }

        public readonly struct Depot
        {
            public readonly string Id;
            public readonly int StockKg;
            public readonly int TargetKg;

            public Depot(string id, int stockKg, int targetKg)
            {
                Id = id;
                StockKg = stockKg;
                TargetKg = targetKg;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly IReadOnlyDictionary<string, int> AllocationsKg;
            public readonly int UnspentKg;

            internal Result(Status state, int unspentKg, Dictionary<string, int> allocations = null)
            {
                State = state;
                UnspentKg = unspentKg;
                AllocationsKg = allocations ?? new Dictionary<string, int>(StringComparer.Ordinal);
            }
        }

        // Valid plans include zero shares. A rejected request issues nothing.
        public static Result Allocate(CargoFit.Feature? declared, int availableKg, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            int untouched = Math.Max(0, availableKg);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Status.Unknown, untouched);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible, untouched);
            if (availableKg < 0 || depots == null)
                return new Result(Status.InvalidInput, untouched);

            var shares = new Dictionary<string, int>(StringComparer.Ordinal);
            long total = 0;
            foreach (var depot in depots)
            {
                if (string.IsNullOrWhiteSpace(depot.Id) || depot.Id != depot.Id.Trim() ||
                    depot.StockKg < 0 || depot.TargetKg < 0 || shares.ContainsKey(depot.Id))
                    return new Result(Status.InvalidInput, availableKg);

                int deficit = Math.Max(0, depot.TargetKg - depot.StockKg);
                shares.Add(depot.Id, deficit);
                total = checked(total + deficit);
            }

            if (total <= availableKg)
                return new Result(total == 0 ? Status.NoAllocation : Status.Allocated,
                    availableKg - (int)total, shares);

            // Count and each mass fit Int32, so both sum and product fit Int64.
            var ranking = new List<(string Id, long Remainder)>();
            int left = availableKg;
            foreach (var depot in depots)
            {
                long numerator = checked((long)availableKg * shares[depot.Id]);
                int whole = (int)(numerator / total);
                shares[depot.Id] = whole;
                left -= whole;
                long remainder = numerator % total;
                if (remainder > 0) ranking.Add((depot.Id, remainder));
            }

            ranking.Sort((a, b) =>
            {
                int order = b.Remainder.CompareTo(a.Remainder);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });
            for (int i = 0; i < left; i++)
                shares[ranking[i].Id]++;

            return new Result(availableKg == 0 ? Status.NoAllocation : Status.Allocated, 0, shares);
        }
    }
}
