using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyCollection
    {
        public readonly struct Apiary
        {
            public readonly string Id;
            public readonly long ReportedBuckets;
            public readonly long BucketsPerPallet;

            public Apiary(string id, long reportedBuckets, long bucketsPerPallet)
            {
                Id = id;
                ReportedBuckets = reportedBuckets;
                BucketsPerPallet = bucketsPerPallet;
            }
        }

        public readonly struct Pickup
        {
            public readonly string ApiaryId;
            public readonly long Buckets;

            public Pickup(string apiaryId, long buckets)
            {
                ApiaryId = apiaryId;
                Buckets = buckets;
            }
        }

        public readonly struct Packing
        {
            public readonly string ApiaryId;
            public readonly long FullPallets;
            public readonly long LooseBuckets;
            public readonly long ExcessBuckets;

            internal Packing(Apiary apiary, long collected)
            {
                ApiaryId = apiary.Id;
                long balance = apiary.ReportedBuckets - collected;
                long remaining = Math.Max(0L, balance);
                FullPallets = remaining / apiary.BucketsPerPallet;
                LooseBuckets = remaining % apiary.BucketsPerPallet;
                ExcessBuckets = Math.Max(0L, -balance);
            }
        }

        // Invalid records throw ArgumentException. A pickup total beyond Int64 throws OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Packing> Rows) Calculate(
            CargoFit.Feature? declared, IEnumerable<Apiary> apiaries, IEnumerable<Pickup> pickups)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Packing>());

            if (apiaries == null) throw new ArgumentNullException(nameof(apiaries));
            if (pickups == null) throw new ArgumentNullException(nameof(pickups));

            var definitions = new SortedDictionary<string, Apiary>(StringComparer.Ordinal);
            var totals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var apiary in apiaries)
            {
                if (string.IsNullOrWhiteSpace(apiary.Id) || apiary.ReportedBuckets < 0 ||
                    apiary.BucketsPerPallet <= 0)
                    throw new ArgumentException($"Invalid apiary: {apiary.Id}", nameof(apiaries));

                definitions.Add(apiary.Id, apiary);
                totals.Add(apiary.Id, 0);
            }

            foreach (var pickup in pickups)
            {
                if (string.IsNullOrWhiteSpace(pickup.ApiaryId) || pickup.Buckets < 0 ||
                    !totals.TryGetValue(pickup.ApiaryId, out long previous))
                    throw new ArgumentException($"Invalid pickup: {pickup.ApiaryId}", nameof(pickups));

                totals[pickup.ApiaryId] = checked(previous + pickup.Buckets);
            }

            var rows = new List<Packing>(definitions.Count);
            foreach (var apiary in definitions.Values)
                rows.Add(new Packing(apiary, totals[apiary.Id]));
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
