using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneySample
    {
        public enum Decision { Release = 1, Hold = 2 }
        public enum Status { Unknown, Incompatible, InvalidData, NoRelease, Released }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Grams;

            public Batch(string id, long grams) => (Id, Grams) = (id, grams);
        }

        public readonly struct Sample
        {
            public readonly string BatchId;
            public readonly long Minute;
            public readonly Decision Decision;

            public Sample(string batchId, long minute, Decision decision) =>
                (BatchId, Minute, Decision) = (batchId, minute, decision);
        }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly long ReleasedGrams;
            public readonly long HeldGrams;
            public readonly long PendingGrams;

            internal Result(Status status, long released = 0, long held = 0, long pending = 0) =>
                (Status, ReleasedGrams, HeldGrams, PendingGrams) = (status, released, held, pending);
        }

        // NoRelease is a valid breakdown with no load available at departure.
        public static Result Evaluate(CargoFit.Feature? declared, long departureMinute,
            IReadOnlyList<Batch> batches, IReadOnlyList<Sample> samples)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (departureMinute < 0 || batches == null || samples == null)
                return invalid;

            var masses = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long pending = 0;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Grams <= 0 ||
                    batch.Grams > long.MaxValue - pending || masses.ContainsKey(batch.Id))
                    return invalid;
                masses.Add(batch.Id, batch.Grams);
                pending += batch.Grams;
            }

            // Even a superseded minute must have a consistent decision.
            var seen = new Dictionary<(string, long), Decision>();
            var latest = new Dictionary<string, Sample>(StringComparer.Ordinal);
            foreach (var sample in samples)
            {
                if (sample.Minute > departureMinute)
                    continue;
                if (sample.Minute < 0 || string.IsNullOrWhiteSpace(sample.BatchId) ||
                    !masses.ContainsKey(sample.BatchId) ||
                    (sample.Decision != Decision.Release && sample.Decision != Decision.Hold))
                    return invalid;

                var key = (sample.BatchId, sample.Minute);
                if (seen.TryGetValue(key, out var previous) && previous != sample.Decision)
                    return invalid;
                seen[key] = sample.Decision;
                if (!latest.TryGetValue(sample.BatchId, out var current) || sample.Minute > current.Minute)
                    latest[sample.BatchId] = sample;
            }

            long released = 0, held = 0;
            foreach (var batch in masses)
            {
                if (!latest.TryGetValue(batch.Key, out var sample))
                    continue;

                pending -= batch.Value;
                if (sample.Decision == Decision.Release)
                    released += batch.Value;
                else
                    held += batch.Value;
            }

            return new Result(released == 0 ? Status.NoRelease : Status.Released, released, held, pending);
        }
    }
}
