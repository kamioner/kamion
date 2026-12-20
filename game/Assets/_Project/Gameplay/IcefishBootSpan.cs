using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishBootSpan
    {
        public sealed class Allocation
        {
            public IReadOnlyList<(string ParticipantId, string PairId)> Matches { get; }
            public IReadOnlyList<string> Missing { get; }
            public bool Complete => Missing.Count == 0;

            internal Allocation(List<(string, string)> matches, List<string> missing)
            {
                Matches = matches.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Invalid declarations stop processing before input validation.
        // Invalid scenario data throws ArgumentException. Shortages retain partial matches.
        public static (CargoFit.Verdict Verdict, Allocation Result) Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int SizeMm)> participants,
            IReadOnlyList<(string Id, int MinMm, int MaxMm)> pairs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (participants == null) throw new ArgumentNullException(nameof(participants));
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));

            var people = new List<(string Id, int SizeMm)>(participants);
            var stock = new List<(string Id, int MinMm, int MaxMm)>(pairs);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var person in people)
                if (string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id) || person.SizeMm <= 0)
                    throw new ArgumentException("Expected unique IDs and positive sizes.", nameof(participants));

            ids.Clear();
            foreach (var pair in stock)
                if (string.IsNullOrWhiteSpace(pair.Id) || !ids.Add(pair.Id) ||
                    pair.MinMm <= 0 || pair.MaxMm < pair.MinMm)
                    throw new ArgumentException("Expected unique IDs and positive closed ranges.", nameof(pairs));

            people.Sort((a, b) => Compare(a.SizeMm, a.Id, b.SizeMm, b.Id));
            stock.Sort((a, b) => Compare(a.MinMm, a.Id, b.MinMm, b.Id));
            var available = new SortedSet<(int MaxMm, string Id)>(
                Comparer<(int MaxMm, string Id)>.Create((a, b) => Compare(a.MaxMm, a.Id, b.MaxMm, b.Id)));
            var matches = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var person in people)
            {
                while (next < stock.Count && stock[next].MinMm <= person.SizeMm)
                {
                    var pair = stock[next++];
                    available.Add((pair.MaxMm, pair.Id));
                }

                // Later sizes can never use an expired pair. Keep the upper endpoint inclusive.
                while (available.Count > 0 && available.Min.MaxMm < person.SizeMm)
                    available.Remove(available.Min);

                if (available.Count == 0)
                {
                    missing.Add(person.Id);
                    continue;
                }

                var best = available.Min;
                available.Remove(best);
                matches.Add((person.Id, best.Id));
            }
            return (verdict, new Allocation(matches, missing));
        }

        private static int Compare(int left, string leftId, int right, string rightId) =>
            left == right ? string.CompareOrdinal(leftId, rightId) : left.CompareTo(right);
    }
}
