using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageBibRun
    {
        public readonly struct Interval
        {
            public readonly int First;
            public readonly int Last;

            public Interval(int first, int last)
            {
                First = first;
                Last = last;
            }
        }

        public sealed class Entry
        {
            public readonly string Id;
            public readonly Interval Numbers;

            public Entry(string id, int first, int last)
            {
                Id = id;
                Numbers = new Interval(first, last);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Interval> Missing { get; }
            public IReadOnlyList<Interval> Excess { get; }
            public IReadOnlyList<Interval> Multiple { get; }

            internal Report(List<Interval> missing, List<Interval> excess, List<Interval> multiple)
            {
                Missing = missing.AsReadOnly();
                Excess = excess.AsReadOnly();
                Multiple = multiple.AsReadOnly();
            }
        }

        // Invalid definitions throw. A transport refusal returns only the CargoFit verdict.
        public static (CargoFit.Verdict Status, Report Plan) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Entry> orders, IReadOnlyList<Entry> crates)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var changes = new SortedDictionary<long, (int Orders, int Crates)>();
            AddEntries(orders, true, nameof(orders));
            AddEntries(crates, false, nameof(crates));

            var missing = new List<Interval>();
            var excess = new List<Interval>();
            var multiple = new List<Interval>();
            int ordered = 0, packed = 0;
            long start = 0;
            foreach (var change in changes)
            {
                // All changes at the same number take effect together after [start, key).
                long end = change.Key - 1;
                if (ordered == 1 && packed == 0) Append(missing, start, end);
                if (ordered == 0 && packed > 0) Append(excess, start, end);
                if (packed > 1) Append(multiple, start, end);

                ordered = checked(ordered + change.Value.Orders);
                packed = checked(packed + change.Value.Crates);
                if (ordered > 1)
                    throw new ArgumentException("Ordered ranges overlap.", nameof(orders));
                start = change.Key;
            }
            return (status, new Report(missing, excess, multiple));

            void AddEntries(IReadOnlyList<Entry> entries, bool order, string parameter)
            {
                if (entries == null) throw new ArgumentNullException(parameter);
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in entries)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id))
                        throw new ArgumentException("Expected a unique nonblank ID per entry.", parameter);
                    var range = entry.Numbers;
                    if (range.First < 1 || range.Last < range.First)
                        throw new ArgumentException("Expected positive, inclusive bib numbers.", parameter);
                    Change(range.First, 1);
                    Change((long)range.Last + 1, -1);
                }

                void Change(long number, int delta)
                {
                    changes.TryGetValue(number, out var counts);
                    if (order) counts.Orders = checked(counts.Orders + delta);
                    else counts.Crates = checked(counts.Crates + delta);
                    changes[number] = counts;
                }
            }
        }

        private static void Append(List<Interval> result, long first, long last)
        {
            int index = result.Count - 1;
            var interval = new Interval(checked((int)first), checked((int)last));
            if (index >= 0 && (long)result[index].Last + 1 == first)
                result[index] = new Interval(result[index].First, interval.Last);
            else
                result.Add(interval);
        }
    }
}
