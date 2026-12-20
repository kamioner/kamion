using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingBinocularSpan
    {
        public sealed class Result
        {
            public IReadOnlyList<(string ParticipantId, string BinocularId)> Pairs { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // A blocked shipment has no result. Valid shortages keep all successful pairs.
        public static (CargoFit.Verdict Status, Result Allocation) Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int SpanMm)> participants,
            IReadOnlyList<(string Id, int MinMm, int MaxMm)> binoculars)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (participants == null) throw new ArgumentNullException(nameof(participants));
            if (binoculars == null) throw new ArgumentNullException(nameof(binoculars));

            var people = new List<(string Id, int SpanMm)>(participants);
            var stock = new List<(string Id, int MinMm, int MaxMm)>(binoculars);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var person in people)
                if (string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id) || person.SpanMm <= 0)
                    throw new ArgumentException("Expected unique nonblank IDs and positive spans.", nameof(participants));

            ids.Clear();
            foreach (var item in stock)
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.MinMm <= 0 || item.MaxMm < item.MinMm)
                    throw new ArgumentException("Expected unique nonblank IDs and positive ordered ranges.", nameof(binoculars));

            people.Sort((a, b) => Compare(a.SpanMm, a.Id, b.SpanMm, b.Id));
            stock.Sort((a, b) => Compare(a.MinMm, a.Id, b.MinMm, b.Id));
            var available = new SortedSet<(int MaxMm, string Id)>(
                Comparer<(int MaxMm, string Id)>.Create((a, b) => Compare(a.MaxMm, a.Id, b.MaxMm, b.Id)));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var person in people)
            {
                while (next < stock.Count && stock[next].MinMm <= person.SpanMm)
                {
                    var item = stock[next++];
                    available.Add((item.MaxMm, item.Id));
                }

                // Later spans cannot use expired ranges. Keep the upper endpoint eligible.
                while (available.Count > 0 && available.Min.MaxMm < person.SpanMm)
                    available.Remove(available.Min);

                if (available.Count == 0)
                    missing.Add(person.Id);
                else
                {
                    var chosen = available.Min;
                    available.Remove(chosen);
                    pairs.Add((person.Id, chosen.Id));
                }
            }
            return (status, new Result(pairs, missing));
        }

        private static int Compare(int left, string leftId, int right, string rightId)
        {
            int order = left.CompareTo(right);
            return order != 0 ? order : string.CompareOrdinal(leftId, rightId);
        }
    }
}
