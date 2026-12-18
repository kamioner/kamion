using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessLabels
    {
        public readonly struct Interval
        {
            public readonly string SectionId;
            public readonly int First, Last;

            public Interval(string sectionId, int first, int last)
            {
                SectionId = sectionId;
                First = first;
                Last = last;
            }

            internal void Validate()
            {
                if (string.IsNullOrWhiteSpace(SectionId) || First < 1 || Last < First)
                    throw new ArgumentException("Expected a section ID and a positive closed interval.");
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Interval> Gaps { get; }
            public IReadOnlyList<Interval> Overlaps { get; }
            public IReadOnlyList<Interval> Outside { get; }
            public bool Feasible => Gaps.Count == 0 && Overlaps.Count == 0 && Outside.Count == 0;

            internal Report(List<Interval> gaps, List<Interval> overlaps, List<Interval> outside)
            {
                Gaps = gaps.AsReadOnly();
                Overlaps = overlaps.AsReadOnly();
                Outside = outside.AsReadOnly();
            }
        }

        // One requirement per section. A label for an unrequested section is entirely outside.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Interval> required,
            IReadOnlyList<(string CrateId, Interval Numbers)> labels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (required == null) throw new ArgumentNullException(nameof(required));
            if (labels == null) throw new ArgumentNullException(nameof(labels));

            var sections = new SortedDictionary<string, Section>(StringComparer.Ordinal);
            foreach (var range in required)
            {
                range.Validate();
                sections.Add(range.SectionId, new Section { Required = range });
            }

            var crates = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (id, range) in labels)
            {
                if (string.IsNullOrWhiteSpace(id) || !crates.Add(id))
                    throw new ArgumentException("Missing or repeated crate ID.", nameof(labels));
                range.Validate();
                if (!sections.TryGetValue(range.SectionId, out var section))
                    sections.Add(range.SectionId, section = new Section());
                section.Change(range.First, 1);
                section.Change((long)range.Last + 1, -1);
            }

            var gaps = new List<Interval>();
            var overlaps = new List<Interval>();
            var outside = new List<Interval>();
            foreach (var entry in sections)
            {
                var section = entry.Value;
                var expected = section.Required;
                // Split at requirement boundaries even when label coverage does not change.
                if (expected.HasValue)
                {
                    section.Change(expected.Value.First, 0);
                    section.Change((long)expected.Value.Last + 1, 0);
                }

                long start = 0;
                long coverage = 0;
                foreach (var change in section.Changes)
                {
                    // Coverage is constant on [start, change.Key). The sentinel can exceed int.MaxValue.
                    bool inside = expected.HasValue && start >= expected.Value.First && start <= expected.Value.Last;
                    if (inside && coverage == 0) Append(gaps, entry.Key, start, change.Key);
                    if (coverage >= 2) Append(overlaps, entry.Key, start, change.Key);
                    if (!inside && coverage > 0) Append(outside, entry.Key, start, change.Key);
                    coverage += change.Value;
                    start = change.Key;
                }
            }
            return (fit.Status, new Report(gaps, overlaps, outside));
        }

        private sealed class Section
        {
            internal Interval? Required;
            internal readonly SortedDictionary<long, long> Changes = new SortedDictionary<long, long>();

            internal void Change(long position, int delta)
            {
                Changes.TryGetValue(position, out long previous);
                Changes[position] = previous + delta;
            }
        }

        private static void Append(List<Interval> output, string id, long start, long endExclusive)
        {
            int last = output.Count - 1;
            var range = new Interval(id, checked((int)start), checked((int)(endExclusive - 1)));
            if (last >= 0 && output[last].SectionId == id && (long)output[last].Last + 1 == start)
                output[last] = new Interval(id, output[last].First, range.Last);
            else
                output.Add(range);
        }
    }
}
