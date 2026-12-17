using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamBatchPick
    {
        public enum Outcome { Skipped, InvalidInput, NoSolution, Partial, Complete }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string FlavorId;
            public readonly int Cartons;
            public readonly long ExpiryMinute;

            public Batch(string id, string flavorId, int cartons, long expiryMinute)
            {
                Id = id;
                FlavorId = flavorId;
                Cartons = cartons;
                ExpiryMinute = expiryMinute;
            }
        }

        // ExpiryMinute is exclusive. Shortage is undefined until a valid order is evaluated.
        public static (CargoFit.Verdict Fit, Outcome Status,
            IReadOnlyList<(string BatchId, int Cartons)> Picks, int? Shortage) Pick(
            CargoFit.Feature? declared, string flavorId, int requestedCartons,
            long deliveryMinute, long minimumMinutes, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            var empty = Array.Empty<(string, int)>();
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.Skipped, empty, null);

            if (batches == null || string.IsNullOrWhiteSpace(flavorId) || requestedCartons < 0 ||
                deliveryMinute < 0 || minimumMinutes < 0 || minimumMinutes > long.MaxValue - deliveryMinute)
                return (fit.Status, Outcome.InvalidInput, empty, null);

            long earliestExpiry = deliveryMinute + minimumMinutes;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Batch>();
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    string.IsNullOrWhiteSpace(batch.FlavorId) || batch.Cartons < 0 || batch.ExpiryMinute < 0)
                    return (fit.Status, Outcome.InvalidInput, empty, null);

                if (batch.FlavorId == flavorId && batch.Cartons > 0 &&
                    batch.ExpiryMinute > deliveryMinute && batch.ExpiryMinute >= earliestExpiry)
                    eligible.Add(batch);
            }

            eligible.Sort((a, b) =>
            {
                int byExpiry = a.ExpiryMinute.CompareTo(b.ExpiryMinute);
                return byExpiry != 0 ? byExpiry : string.CompareOrdinal(a.Id, b.Id);
            });

            var picks = new List<(string, int)>();
            int remaining = requestedCartons;
            foreach (var batch in eligible)
            {
                if (remaining == 0) break;
                int take = Math.Min(remaining, batch.Cartons);
                picks.Add((batch.Id, take));
                remaining -= take;
            }

            var status = remaining == 0 ? Outcome.Complete :
                picks.Count == 0 ? Outcome.NoSolution : Outcome.Partial;
            return (fit.Status, status, picks.AsReadOnly(), remaining);
        }
    }
}
