using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryRelease
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Released }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<string> Released { get; }
            public IReadOnlyList<string> Blocked { get; }
            public IReadOnlyList<string> Uninspected { get; }

            internal Result(Status state, string[] released = null, string[] blocked = null,
                string[] uninspected = null)
            {
                State = state;
                Released = released ?? Array.Empty<string>();
                Blocked = blocked ?? Array.Empty<string>();
                Uninspected = uninspected ?? Array.Empty<string>();
            }
        }

        // Simulation minutes from a common epoch. Compare directly, even at long.MaxValue.
        public static Result Evaluate(CargoFit.Feature? declared, long departureMinute,
            IEnumerable<string> batchIds,
            IEnumerable<(string BatchId, long Minute, bool Approved)> inspections)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (departureMinute < 0 || batchIds == null || inspections == null)
                return new Result(Status.InvalidInput);

            var batches = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in batchIds)
                if (string.IsNullOrWhiteSpace(id) || !batches.Add(id))
                    return new Result(Status.InvalidInput);

            // Keep earlier verdicts too, so a newer entry cannot hide a conflict.
            var seen = new Dictionary<(string, long), bool>();
            var latest = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var entry in inspections)
            {
                if (entry.Minute > departureMinute) continue;
                if (entry.Minute < 0 || !batches.Contains(entry.BatchId))
                    return new Result(Status.InvalidInput);

                var key = (entry.BatchId, entry.Minute);
                if (seen.TryGetValue(key, out bool prior) && prior != entry.Approved)
                    return new Result(Status.InvalidInput);
                seen[key] = entry.Approved;
                if (!latest.TryGetValue(entry.BatchId, out long minute) || entry.Minute > minute)
                    latest[entry.BatchId] = entry.Minute;
            }

            var released = new List<string>();
            var blocked = new List<string>();
            var uninspected = new List<string>();
            foreach (var id in batches)
            {
                if (!latest.TryGetValue(id, out long minute)) uninspected.Add(id);
                else if (seen[(id, minute)]) released.Add(id);
                else blocked.Add(id);
            }

            return new Result(released.Count == 0 ? Status.NoSolution : Status.Released,
                released.ToArray(), blocked.ToArray(), uninspected.ToArray());
        }
    }
}
