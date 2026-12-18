using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoDoors
    {
        public enum Door { Rear, Side }
        public enum Status { Unknown, Incompatible, InvalidData, Measured }

        public readonly struct Report
        {
            public readonly string Id;
            public readonly Door Source;
            public readonly long From;
            public readonly long To;

            public Report(string id, Door source, long from, long to)
            {
                Id = id;
                Source = source;
                From = from;
                To = to;
            }
        }

        // All intervals are [from, to) in continuous simulation minutes.
        // Durations are meaningful only for Measured, including an empty union.
        public static (Status Outcome, long TotalMinutes, long LongestMinutes) Measure(
            CargoFit.Feature? declared, long stopFrom, long stopTo, IReadOnlyList<Report> reports)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, 0, 0);
            if (stopFrom < 0 || stopTo <= stopFrom || reports == null)
                return (Status.InvalidData, 0, 0);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var spans = new List<(long From, long To, string Id)>();
            foreach (var report in reports)
            {
                if (string.IsNullOrWhiteSpace(report.Id) || !ids.Add(report.Id) ||
                    (report.Source != Door.Rear && report.Source != Door.Side) ||
                    report.From < 0 || report.To <= report.From)
                    return (Status.InvalidData, 0, 0);

                long from = Math.Max(stopFrom, report.From);
                long to = Math.Min(stopTo, report.To);
                if (from < to) spans.Add((from, to, report.Id));
            }

            spans.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            // Only uncovered minutes are added, so total cannot exceed stopTo - stopFrom.
            long start = stopFrom, end = stopFrom, total = 0, longest = 0;
            foreach (var span in spans)
            {
                if (span.To <= end) continue;
                if (span.From > end) start = span.From;
                total = checked(total + (span.To - Math.Max(end, span.From)));
                end = span.To;
                longest = Math.Max(longest, end - start);
            }
            return (Status.Measured, total, longest);
        }
    }
}
