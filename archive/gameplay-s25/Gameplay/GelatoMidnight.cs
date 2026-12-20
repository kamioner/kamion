using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoMidnight
    {
        public readonly struct Run
        {
            public readonly string Id;
            public readonly long Start, End;

            public Run(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly long BookedAt, Grosze;

            public Receipt(string id, long bookedAt, long grosze)
            {
                Id = id;
                BookedAt = bookedAt;
                Grosze = grosze;
            }
        }

        public enum Outcome { Blocked, InvalidData, Reported }

        // Day zero begins at simulation minute zero. Runs use [Start, End).
        // Validate the entire history, but only sum receipts booked within this day.
        public static (CargoFit.Verdict Fit, Outcome Status, long Minutes, long Grosze) Summarize(
            CargoFit.Feature? declared, long day, IReadOnlyList<Run> runs, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, 0, 0);

            const long minutesPerDay = 24 * 60;
            var invalid = (fit, Outcome.InvalidData, 0L, 0L);
            if (day < 0 || day >= long.MaxValue / minutesPerDay || runs == null || receipts == null)
                return invalid;

            long start = day * minutesPerDay;
            long end = start + minutesPerDay;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Run>(runs.Count);
            foreach (var run in runs)
            {
                if (string.IsNullOrWhiteSpace(run.Id) || !ids.Add(run.Id) ||
                    run.Start < 0 || run.End <= run.Start)
                    return invalid;
                ordered.Add(run);
            }

            ordered.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));
            long minutes = 0;
            long previousEnd = 0;
            foreach (var run in ordered)
            {
                if (run.Start < previousEnd) return invalid;
                previousEnd = run.End;
                if (run.Start < end && run.End > start)
                    minutes += Math.Min(run.End, end) - Math.Max(run.Start, start);
            }

            ids.Clear(); // Receipt IDs are independent of run IDs.
            long grosze = 0;
            foreach (var receipt in receipts)
            {
                if (string.IsNullOrWhiteSpace(receipt.Id) || !ids.Add(receipt.Id) ||
                    receipt.BookedAt < 0 || receipt.Grosze <= 0)
                    return invalid;
                if (receipt.BookedAt < start || receipt.BookedAt >= end) continue;
                if (receipt.Grosze > long.MaxValue - grosze) return invalid;
                grosze += receipt.Grosze;
            }
            return (fit, Outcome.Reported, minutes, grosze);
        }
    }
}
