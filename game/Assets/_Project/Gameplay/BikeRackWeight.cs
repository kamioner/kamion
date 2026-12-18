using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeRackWeight
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Overload
        {
            public readonly string RackId;
            public readonly long GrossGrams;
            public readonly long ExcessGrams;

            internal Overload(string rackId, long grossGrams, long excessGrams)
            {
                RackId = rackId;
                GrossGrams = grossGrams;
                ExcessGrams = excessGrams;
            }
        }

        // NoSolution means every rack is within its limit, including exact equality.
        public static (Status Outcome, IReadOnlyList<Overload> Overloaded) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long TareGrams, long LimitGrams)> racks,
            IReadOnlyList<(string Id, string RackId, long WeightGrams)> bikes)
        {
            var empty = Array.Empty<Overload>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty);
            if (racks == null || bikes == null) return (Status.InvalidInput, empty);

            var gross = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || rack.TareGrams < 0 ||
                    rack.LimitGrams < 0 || gross.ContainsKey(rack.Id))
                    return (Status.InvalidInput, empty);
                gross.Add(rack.Id, rack.TareGrams);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bike in bikes)
            {
                if (string.IsNullOrWhiteSpace(bike.Id) || !seen.Add(bike.Id) ||
                    string.IsNullOrWhiteSpace(bike.RackId) ||
                    !gross.TryGetValue(bike.RackId, out long current) ||
                    bike.WeightGrams < 0 || bike.WeightGrams > long.MaxValue - current)
                    return (Status.InvalidInput, empty);
                gross[bike.RackId] = current + bike.WeightGrams;
            }

            var overloaded = new List<Overload>();
            foreach (var rack in racks)
            {
                long total = gross[rack.Id];
                if (total > rack.LimitGrams)
                    overloaded.Add(new Overload(rack.Id, total, total - rack.LimitGrams));
            }

            overloaded.Sort((a, b) =>
            {
                int order = b.ExcessGrams.CompareTo(a.ExcessGrams);
                return order != 0 ? order : string.CompareOrdinal(a.RackId, b.RackId);
            });
            return (overloaded.Count == 0 ? Status.NoSolution : Status.Success, overloaded);
        }
    }
}
