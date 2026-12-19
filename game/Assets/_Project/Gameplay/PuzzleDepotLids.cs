using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class PuzzleDepotLids
    {
        public sealed class Part
        {
            public string Id { get; }
            public string Edition { get; }
            public string Language { get; }
            public string Format { get; }

            public Part(string id, string edition, string language, string format)
            {
                Id = id;
                Edition = edition;
                Language = language;
                Format = format;
            }

            internal (string, string, string) Key => (Edition, Language, Format);
        }

        public sealed class Result
        {
            public IReadOnlyList<(string LidId, string BaseId)> Pairs { get; }
            public IReadOnlyList<string> RemainingLids { get; }
            public IReadOnlyList<string> RemainingBases { get; }

            internal Result(List<(string, string)> pairs, List<string> lids, List<string> bases)
            {
                Pairs = pairs.AsReadOnly();
                RemainingLids = lids.AsReadOnly();
                RemainingBases = bases.AsReadOnly();
            }
        }

        // Physical IDs are unique across both inventories. Artwork is not a matching key.
        public static (CargoFit.Verdict Status, Result Result) Match(
            CargoFit.Feature? declared, IEnumerable<Part> lids, IEnumerable<Part> bases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var available = SortedParts(bases, ids, nameof(bases))
                .GroupBy(part => part.Key)
                .ToDictionary(group => group.Key, group => new Queue<string>(group.Select(p => p.Id)));

            var pairs = new List<(string, string)>();
            var remaining = new List<string>();
            foreach (var lid in SortedParts(lids, ids, nameof(lids)))
            {
                if (available.TryGetValue(lid.Key, out var queue) && queue.Count > 0)
                    pairs.Add((lid.Id, queue.Dequeue()));
                else
                    remaining.Add(lid.Id);
            }

            var unused = available.Values.SelectMany(queue => queue).OrderBy(id => id, StringComparer.Ordinal);
            return (fit.Status, new Result(pairs, remaining, unused.ToList()));
        }

        private static List<Part> SortedParts(IEnumerable<Part> parts, HashSet<string> ids, string name)
        {
            if (parts == null) throw new ArgumentNullException(name);
            var copy = new List<Part>();
            foreach (var part in parts)
            {
                if (part == null || string.IsNullOrWhiteSpace(part.Id) ||
                    string.IsNullOrWhiteSpace(part.Edition) || string.IsNullOrWhiteSpace(part.Language) ||
                    string.IsNullOrWhiteSpace(part.Format))
                    throw new ArgumentException("Part and all its identifiers are required.", name);
                if (!ids.Add(part.Id))
                    throw new ArgumentException("Duplicate part ID: " + part.Id, name);
                copy.Add(part);
            }
            copy.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return copy;
        }
    }
}
