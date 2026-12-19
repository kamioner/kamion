using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotBags
    {
        public readonly struct Recipe
        {
            public readonly string EditionId;
            public readonly IReadOnlyList<string> Codes;

            public Recipe(string editionId, IReadOnlyList<string> codes)
            {
                EditionId = editionId;
                Codes = codes;
            }
        }

        public readonly struct Box
        {
            public readonly string Id;
            public readonly string EditionId;
            public readonly IReadOnlyList<string> Scans;

            public Box(string id, string editionId, IReadOnlyList<string> scans)
            {
                Id = id;
                EditionId = editionId;
                Scans = scans;
            }
        }

        public sealed class Report
        {
            public string BoxId { get; }
            public IReadOnlyList<(string Code, int Count)> Missing { get; }
            public IReadOnlyList<(string Code, int Count)> Surplus { get; }

            internal Report(string id, SortedDictionary<string, int> balance)
            {
                BoxId = id;
                var missing = new List<(string, int)>();
                var surplus = new List<(string, int)>();
                foreach (var pair in balance)
                {
                    if (pair.Value < 0) missing.Add((pair.Key, checked(-pair.Value)));
                    if (pair.Value > 0) surplus.Add((pair.Key, pair.Value));
                }
                Missing = missing.AsReadOnly();
                Surplus = surplus.AsReadOnly();
            }
        }

        // Every occurrence represents one bag, including repeated recipe codes.
        public static (CargoFit.Verdict Status, IReadOnlyList<Report> Reports) Check(
            CargoFit.Feature? declared, IReadOnlyList<Recipe> recipes, IReadOnlyList<Box> boxes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (recipes == null) throw new ArgumentNullException(nameof(recipes));
            if (boxes == null) throw new ArgumentNullException(nameof(boxes));

            var editions = new Dictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal);
            foreach (var recipe in recipes)
            {
                ValidateId(recipe.EditionId);
                if (recipe.Codes == null || recipe.Codes.Count == 0)
                    throw new ArgumentException("Empty recipe.", nameof(recipes));
                var required = new SortedDictionary<string, int>(StringComparer.Ordinal);
                Accumulate(required, recipe.Codes, -1);
                editions.Add(recipe.EditionId, required);
            }

            var reports = new SortedDictionary<string, Report>(StringComparer.Ordinal);
            foreach (var box in boxes)
            {
                ValidateId(box.Id);
                ValidateId(box.EditionId);
                if (!editions.TryGetValue(box.EditionId, out var required))
                    throw new ArgumentException("Unknown edition.", nameof(boxes));

                var balance = new SortedDictionary<string, int>(required, StringComparer.Ordinal);
                Accumulate(balance, box.Scans, 1);
                reports.Add(box.Id, new Report(box.Id, balance));
            }
            return (fit.Status, new List<Report>(reports.Values).AsReadOnly());
        }

        private static void Accumulate(SortedDictionary<string, int> balance,
            IReadOnlyList<string> codes, int delta)
        {
            if (codes == null) throw new ArgumentNullException(nameof(codes));
            foreach (string code in codes)
            {
                ValidateId(code);
                balance.TryGetValue(code, out int previous);
                balance[code] = checked(previous + delta);
            }
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank identifier without outer whitespace.", nameof(id));
        }
    }
}
