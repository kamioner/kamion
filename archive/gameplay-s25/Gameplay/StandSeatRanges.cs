using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandSeatRanges
    {
        public readonly struct Row
        {
            public readonly string Id;
            public readonly int Count;
            public Row(string id, int count) => (Id, Count) = (id, count);
        }

        public readonly struct Package
        {
            public readonly string Id, RowId;
            public readonly int First, Last;
            public Package(string id, string rowId, int first, int last) =>
                (Id, RowId, First, Last) = (id, rowId, first, last);
        }

        public readonly struct Segment
        {
            public readonly int First, Last;
            public Segment(int first, int last) => (First, Last) = (first, last);
        }

        public sealed class Report
        {
            public string RowId { get; }
            public IReadOnlyList<Segment> Missing { get; }
            public IReadOnlyList<Segment> Overlaps { get; }
            public IReadOnlyList<Segment> Outside { get; }

            internal Report(string id, List<Segment> missing, List<Segment> overlaps, List<Segment> outside)
            {
                RowId = id;
                Missing = missing.AsReadOnly();
                Overlaps = overlaps.AsReadOnly();
                Outside = outside.AsReadOnly();
            }
        }

        // Invalid definitions throw only after the pallet check. Coverage defects are data in the report.
        public static (CargoFit.Verdict Status, IReadOnlyList<Report> Rows) Check(
            CargoFit.Feature? declared, IReadOnlyList<Row> rows, IReadOnlyList<Package> packages)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (rows == null) throw new ArgumentNullException(nameof(rows));
            if (packages == null) throw new ArgumentNullException(nameof(packages));
            if (rows.Count == 0) throw new ArgumentException("Expected a row.", nameof(rows));

            var events = new Dictionary<string, SortedDictionary<long, long>>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || row.Count <= 0 || events.ContainsKey(row.Id))
                    throw new ArgumentException("Invalid or duplicate row.", nameof(rows));
                // Half-open boundaries need one more bit even for a valid int.MaxValue seat.
                events.Add(row.Id, new SortedDictionary<long, long> { [1] = 0, [row.Count + 1L] = 0 });
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in packages)
            {
                if (string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) || p.First > p.Last ||
                    string.IsNullOrWhiteSpace(p.RowId) || !events.TryGetValue(p.RowId, out var changes))
                    throw new ArgumentException("Invalid or duplicate package or unknown row.", nameof(packages));
                AddChange(changes, p.First, 1);
                AddChange(changes, p.Last + 1L, -1);
            }

            var result = new List<Report>();
            foreach (var row in rows) result.Add(Scan(row, events[row.Id]));
            return (fit.Status, result.AsReadOnly());
        }

        static void AddChange(SortedDictionary<long, long> changes, long at, int delta)
        {
            changes.TryGetValue(at, out long current);
            changes[at] = checked(current + delta);
        }

        static Report Scan(Row row, SortedDictionary<long, long> changes)
        {
            var missing = new List<Segment>();
            var overlaps = new List<Segment>();
            var outside = new List<Segment>();
            long start = int.MinValue, active = 0;
            foreach (var change in changes)
            {
                if (start < change.Key)
                {
                    bool inside = start >= 1 && start <= row.Count;
                    long end = change.Key - 1;
                    if (inside && active == 0) Append(missing, start, end);
                    if (inside && active >= 2) Append(overlaps, start, end);
                    if (!inside && active > 0) Append(outside, start, end);
                }
                active = checked(active + change.Value);
                start = change.Key;
            }
            return new Report(row.Id, missing, overlaps, outside);
        }

        static void Append(List<Segment> segments, long first, long last)
        {
            int i = segments.Count - 1;
            if (i >= 0 && segments[i].Last + 1L == first)
                segments[i] = new Segment(segments[i].First, checked((int)last));
            else
                segments.Add(new Segment(checked((int)first), checked((int)last)));
        }
    }
}
