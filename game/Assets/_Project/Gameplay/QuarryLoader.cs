using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryLoader
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoWindow, Found }

        public readonly struct Busy
        {
            public readonly long From, To;

            public Busy(long from, long to)
            {
                From = from;
                To = to;
            }
        }

        public readonly struct Loader
        {
            public readonly string Id;
            public readonly IReadOnlyList<Busy> Schedule;

            public Loader(string id, IReadOnlyList<Busy> schedule)
            {
                Id = id;
                Schedule = schedule;
            }
        }

        // All times are simulation minutes from one epoch. Intervals are [from, to).
        public static (Status Status, string LoaderId, long? Start) Find(
            CargoFit.Feature? declared, long arrival, long closing, long duration,
            IReadOnlyList<Loader> loaders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    null, null);

            if (arrival < 0 || closing < arrival || duration <= 0 || loaders == null)
                return (Status.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestStart = closing;
            foreach (var loader in loaders)
            {
                if (string.IsNullOrWhiteSpace(loader.Id) || !ids.Add(loader.Id) || loader.Schedule == null)
                    return (Status.InvalidInput, null, null);

                var periods = new List<Busy>(loader.Schedule);
                foreach (var period in periods)
                    if (period.From < 0 || period.To <= period.From)
                        return (Status.InvalidInput, null, null);

                periods.Sort((a, b) => a.From.CompareTo(b.From));
                long start = arrival;
                foreach (var period in periods)
                {
                    // Compare gaps without adding duration. Nested periods never move start back.
                    if (period.From - start >= duration) break;
                    start = Math.Max(start, period.To);
                }

                if (closing - start >= duration &&
                    (start < bestStart || (start == bestStart && string.CompareOrdinal(loader.Id, bestId) < 0)))
                {
                    bestId = loader.Id;
                    bestStart = start;
                }
            }

            if (bestId == null) return (Status.NoWindow, null, null);
            return (Status.Found, bestId, bestStart);
        }
    }
}
