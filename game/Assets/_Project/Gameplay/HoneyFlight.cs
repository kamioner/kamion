using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyFlight
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoGroups, Grouped }

        public readonly struct Bucket
        {
            public readonly string Id;
            public readonly string VarietyId;
            public readonly int? HarvestYear;
            public readonly long NetGrams;

            public Bucket(string id, string varietyId, int? harvestYear, long netGrams)
            {
                Id = id;
                VarietyId = varietyId;
                HarvestYear = harvestYear;
                NetGrams = netGrams;
            }
        }

        public readonly struct Group
        {
            public readonly string VarietyId;
            public readonly int HarvestYear;
            public readonly long NetGrams;

            internal Group(string varietyId, int harvestYear, long netGrams)
            {
                VarietyId = varietyId;
                HarvestYear = harvestYear;
                NetGrams = netGrams;
            }
        }

        // A null year leaves the bucket identifiable but outside every harvest.
        public static (Status Status, IReadOnlyList<Group> Groups, IReadOnlyList<Bucket> MissingYear)
            Split(CargoFit.Feature? declared, IReadOnlyList<Bucket> buckets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Empty(fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown);
            if (buckets == null) return Empty(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(string Variety, int Year), long>();
            var missing = new List<Bucket>();
            foreach (var bucket in buckets)
            {
                if (string.IsNullOrWhiteSpace(bucket.Id) || !ids.Add(bucket.Id) ||
                    string.IsNullOrWhiteSpace(bucket.VarietyId) || bucket.NetGrams <= 0 ||
                    bucket.HarvestYear < DateTime.MinValue.Year || bucket.HarvestYear > DateTime.MaxValue.Year)
                    return Empty(Status.InvalidData);

                if (!bucket.HarvestYear.HasValue)
                {
                    missing.Add(bucket);
                    continue;
                }

                var key = (bucket.VarietyId, bucket.HarvestYear.Value);
                totals.TryGetValue(key, out long grams);
                if (grams > long.MaxValue - bucket.NetGrams) return Empty(Status.InvalidData);
                totals[key] = grams + bucket.NetGrams;
            }

            var groups = new List<Group>(totals.Count);
            foreach (var entry in totals)
                groups.Add(new Group(entry.Key.Variety, entry.Key.Year, entry.Value));

            groups.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.VarietyId, b.VarietyId);
                return order != 0 ? order : a.HarvestYear.CompareTo(b.HarvestYear);
            });
            missing.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (groups.Count == 0 ? Status.NoGroups : Status.Grouped, groups, missing);
        }

        private static (Status, IReadOnlyList<Group>, IReadOnlyList<Bucket>) Empty(Status status)
            => (status, Array.Empty<Group>(), Array.Empty<Bucket>());
    }
}
