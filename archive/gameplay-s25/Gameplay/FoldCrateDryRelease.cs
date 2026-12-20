using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateDryRelease
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long RequiredMinutes;
            public Batch(string id, long requiredMinutes)
            {
                Id = id;
                RequiredMinutes = requiredMinutes;
            }
        }

        public readonly struct Wash
        {
            public readonly string Id, BatchId;
            public readonly long End;
            public Wash(string id, string batchId, long end)
            {
                Id = id;
                BatchId = batchId;
                End = end;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Start, End;
            public Stop(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Result
        {
            public readonly string BatchId, WashId;
            public readonly long RemainingMinutes;
            public bool NoCompletedWash => WashId == null;
            public bool Ready => !NoCompletedWash && RemainingMinutes == 0;

            internal Result(Batch batch, Wash wash, long active)
            {
                BatchId = batch.Id;
                WashId = wash.Id;
                RemainingMinutes = Math.Max(0L, batch.RequiredMinutes - active);
            }
        }

        // Invalid definitions throw. A valid batch without a completed wash stays blocked.
        public static (CargoFit.Verdict Status, IReadOnlyList<Result> Results) Check(
            CargoFit.Feature? declared, long inspection, IReadOnlyList<Batch> batches,
            IReadOnlyList<Wash> washes, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (inspection < 0) throw new ArgumentOutOfRangeException(nameof(inspection));
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (washes == null) throw new ArgumentNullException(nameof(washes));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var ordered = new SortedDictionary<string, Batch>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.RequiredMinutes < 0)
                    throw new ArgumentException("Invalid batch.", nameof(batches));
                ordered.Add(batch.Id, batch);
            }

            var latest = new Dictionary<string, Wash>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var wash in washes)
            {
                if (string.IsNullOrWhiteSpace(wash.Id) || !ids.Add(wash.Id) ||
                    wash.BatchId == null || !ordered.ContainsKey(wash.BatchId) || wash.End < 0)
                    throw new ArgumentException("Invalid wash.", nameof(washes));
                if (wash.End > inspection) continue;
                if (!latest.TryGetValue(wash.BatchId, out var previous) ||
                    wash.End > previous.End || (wash.End == previous.End &&
                    string.CompareOrdinal(wash.Id, previous.Id) < 0))
                    latest[wash.BatchId] = wash;
            }

            ids.Clear();
            var sorted = new List<Stop>();
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) ||
                    stop.Start < 0 || stop.End <= stop.Start)
                    throw new ArgumentException("Invalid stop.", nameof(stops));
                if (stop.Start < inspection) sorted.Add(stop);
            }
            sorted.Sort((a, b) => a.Start.CompareTo(b.Start));

            var results = new List<Result>();
            foreach (var batch in ordered.Values)
            {
                latest.TryGetValue(batch.Id, out var wash);
                long active = wash.Id == null ? 0 : ActiveMinutes(wash.End, inspection, sorted);
                results.Add(new Result(batch, wash, active));
            }
            return (fit.Status, results.AsReadOnly());
        }

        // Count only disjoint gaps within [endOfWash, inspection). Their sum fits in long.
        private static long ActiveMinutes(long endOfWash, long inspection, List<Stop> sorted)
        {
            long cursor = endOfWash;
            long active = 0;
            checked
            {
                foreach (var stop in sorted)
                {
                    if (stop.End <= cursor) continue;
                    if (stop.Start > cursor) active += stop.Start - cursor;
                    cursor = stop.End;
                    if (cursor >= inspection) return active;
                }
                return active + (inspection - cursor);
            }
        }
    }
}
