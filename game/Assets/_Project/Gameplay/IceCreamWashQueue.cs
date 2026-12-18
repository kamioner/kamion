using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamWashQueue
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Scheduled }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly IReadOnlyList<(string BatchId, string StationId, long Start, long End)> Schedule;
            public readonly IReadOnlyList<string> LateBatchIds;

            internal Result(Status state,
                (string, string, long, long)[] schedule = null, string[] late = null)
            {
                State = state;
                Schedule = schedule ?? Array.Empty<(string, string, long, long)>();
                LateBatchIds = late ?? Array.Empty<string>();
            }
        }

        // All times are minutes from one epoch. Each batch occupies one station for [Start, End).
        public static Result Plan(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long ReturnMinute, long WashMinutes)> batches,
            IReadOnlyList<(string Id, long AvailableMinute)> stations, long departureMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidInput);
            if (batches == null || stations == null || departureMinute < 0) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var queue = new List<(string Id, long ReturnMinute, long WashMinutes)>(batches);
            foreach (var batch in queue)
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.ReturnMinute < 0 || batch.WashMinutes < 0) return invalid;

            ids.Clear();
            var bays = new List<(string Id, long AvailableMinute)>(stations);
            foreach (var bay in bays)
                if (string.IsNullOrWhiteSpace(bay.Id) || !ids.Add(bay.Id) ||
                    bay.AvailableMinute < 0) return invalid;

            if (queue.Count > 0 && bays.Count == 0) return new Result(Status.NoSolution);

            queue.Sort((a, b) => a.ReturnMinute != b.ReturnMinute
                ? a.ReturnMinute.CompareTo(b.ReturnMinute) : string.CompareOrdinal(a.Id, b.Id));
            // Stations already free at return tie on start time. Keep the first ordinal ID.
            bays.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var schedule = new (string, string, long, long)[queue.Count];
            var late = new List<string>();
            for (int i = 0; i < queue.Count; i++)
            {
                var batch = queue[i];
                int best = 0;
                long start = Math.Max(batch.ReturnMinute, bays[0].AvailableMinute);
                for (int j = 1; j < bays.Count && start > batch.ReturnMinute; j++)
                {
                    long candidate = Math.Max(batch.ReturnMinute, bays[j].AvailableMinute);
                    if (candidate >= start) continue;
                    start = candidate;
                    best = j;
                }

                if (batch.WashMinutes > long.MaxValue - start) return invalid;
                long end = start + batch.WashMinutes;
                string station = bays[best].Id;
                bays[best] = (station, end);
                schedule[i] = (batch.Id, station, start, end);
                if (end > departureMinute) late.Add(batch.Id);
            }
            return new Result(Status.Scheduled, schedule, late.ToArray());
        }
    }
}
