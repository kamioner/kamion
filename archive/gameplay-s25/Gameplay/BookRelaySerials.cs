using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelaySerials
    {
        public readonly struct Interval
        {
            public readonly int First, Last;
            public Interval(int first, int last) => (First, Last) = (first, last);
        }

        public sealed class Report
        {
            public string TitleId { get; }
            public IReadOnlyList<Interval> Gaps { get; }

            internal Report(string id, Interval expected, SortedSet<int> seen)
            {
                TitleId = id;
                var gaps = new List<Interval>();
                // The cursor can be one past int.MaxValue.
                long next = expected.First;
                foreach (int number in seen)
                {
                    if (next < number) gaps.Add(new Interval((int)next, number - 1));
                    next = (long)number + 1;
                }
                if (next <= expected.Last) gaps.Add(new Interval((int)next, expected.Last));
                Gaps = gaps.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Report> Titles { get; }
            // One entry per extra scan, in input order across all titles.
            public IReadOnlyList<(string TitleId, int Number)> Duplicates { get; }

            internal Result(List<Report> titles, List<(string, int)> duplicates)
            {
                Titles = titles.AsReadOnly();
                Duplicates = duplicates.AsReadOnly();
            }
        }

        // One inclusive, positive range per title in this annual collection.
        // Only compatible trips consume inputs. Invalid manifests throw ArgumentException.
        public static (CargoFit.Verdict Verdict, Result Data) Check(
            CargoFit.Feature? declared,
            IEnumerable<(string TitleId, Interval Range)> expected,
            IEnumerable<(string TitleId, int Number)> scans)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var titles = new SortedDictionary<string, (Interval Range, SortedSet<int> Seen)>(
                StringComparer.Ordinal);
            foreach (var (id, range) in expected)
            {
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || titles.ContainsKey(id))
                    throw new ArgumentException("Invalid or repeated title ID.", nameof(expected));
                if (range.First <= 0 || range.Last < range.First)
                    throw new ArgumentException("Invalid issue range.", nameof(expected));
                titles.Add(id, (range, new SortedSet<int>()));
            }
            if (titles.Count == 0) throw new ArgumentException("No titles.", nameof(expected));

            var duplicates = new List<(string, int)>();
            foreach (var (id, number) in scans)
            {
                if (id == null || !titles.TryGetValue(id, out var title))
                    throw new ArgumentException("Unknown title ID.", nameof(scans));
                if (number < title.Range.First || number > title.Range.Last)
                    throw new ArgumentException("Issue outside expected range.", nameof(scans));
                if (!title.Seen.Add(number)) duplicates.Add((id, number));
            }

            var reports = new List<Report>();
            foreach (var title in titles)
                reports.Add(new Report(title.Key, title.Value.Range, title.Value.Seen));
            return (verdict, new Result(reports, duplicates));
        }
    }
}
