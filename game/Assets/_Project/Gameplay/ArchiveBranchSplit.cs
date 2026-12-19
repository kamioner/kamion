using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveBranchSplit
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly string[] Deliver, Collect;

            public Stop(string id, string[] deliver, string[] collect)
            {
                Id = id;
                Deliver = deliver;
                Collect = collect;
            }
        }

        public enum Outcome { InvalidData, Feasible, OverCapacity, MissingPallet, AlreadyLoaded }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly int? Peak;
            public readonly bool OverAtStart;
            public readonly string FirstOverStop, FailureStop, PalletId;

            internal Result(Outcome status, int? peak = null, bool overAtStart = false,
                string firstOverStop = null, string failureStop = null, string palletId = null)
            {
                Status = status;
                Peak = peak;
                OverAtStart = overAtStart;
                FirstOverStop = firstOverStop;
                FailureStop = failureStop;
                PalletId = palletId;
            }
        }

        // Each ID occupies one slot. A stop ID identifies a visit, not a branch.
        public static (CargoFit.Verdict Fit, Result? Operation) Check(
            CargoFit.Feature? declared, int capacity, string[] initial, Stop[] stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            var loaded = new HashSet<string>(StringComparer.Ordinal);
            if (capacity <= 0 || stops == null || !AddUnique(initial, loaded))
                return (fit, new Result(Outcome.InvalidData));

            // Validate the entire manifest before reporting any operational failure.
            var visits = new HashSet<string>(StringComparer.Ordinal);
            var batch = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (!Valid(stop.Id) || !visits.Add(stop.Id) ||
                    !AddUnique(stop.Deliver, batch) || !AddUnique(stop.Collect, batch))
                    return (fit, new Result(Outcome.InvalidData));
            }

            // Count is bounded by the set size. Never sum all pickups into an int.
            int peak = loaded.Count;
            bool overAtStart = peak > capacity;
            string firstOver = null;
            foreach (var stop in stops)
            {
                foreach (string id in stop.Deliver)
                    if (!loaded.Remove(id))
                        return (fit, new Result(Outcome.MissingPallet, peak, overAtStart, firstOver, stop.Id, id));

                foreach (string id in stop.Collect)
                {
                    if (loaded.Contains(id))
                        return (fit, new Result(Outcome.AlreadyLoaded, peak, overAtStart, firstOver, stop.Id, id));
                    if (loaded.Count == int.MaxValue) return (fit, new Result(Outcome.InvalidData));
                    loaded.Add(id);
                }

                // Peak covers the start and completed stops, even after an overload.
                peak = Math.Max(peak, loaded.Count);
                if (firstOver == null && loaded.Count > capacity) firstOver = stop.Id;
            }

            return (fit, new Result(peak > capacity ? Outcome.OverCapacity : Outcome.Feasible,
                peak, overAtStart, firstOver));
        }

        static bool Valid(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool AddUnique(string[] ids, HashSet<string> batch)
        {
            if (ids == null) return false;
            batch.Clear();
            foreach (string id in ids)
                if (!Valid(id) || !batch.Add(id)) return false;
            return true;
        }
    }
}
