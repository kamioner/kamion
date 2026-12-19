using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotSheets
    {
        public sealed class Artwork
        {
            public string Id { get; }
            public IReadOnlyList<(string PatternId, long PerBox)> Recipe { get; }
            public IReadOnlyList<(string PatternId, long GoodSheets)> Stock { get; }

            public Artwork(string id, IReadOnlyList<(string PatternId, long PerBox)> recipe,
                IReadOnlyList<(string PatternId, long GoodSheets)> stock)
            {
                Id = id;
                Recipe = recipe;
                Stock = stock;
            }
        }

        public sealed class Yield
        {
            public string ArtworkId { get; }
            public long CompleteSets { get; }
            public IReadOnlyList<string> LimitingPatterns { get; }

            internal Yield(string artworkId, long completeSets, List<string> limits)
            {
                ArtworkId = artworkId;
                CompleteSets = completeSets;
                LimitingPatterns = limits.AsReadOnly();
            }
        }

        // A blocked course has no results. A valid shortage yields zero sets.
        public static (CargoFit.Verdict Status, IReadOnlyList<Yield> Results) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Artwork> artworks)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (artworks == null) throw new ArgumentNullException(nameof(artworks));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Yield>();
            foreach (var art in artworks)
            {
                if (art == null || string.IsNullOrWhiteSpace(art.Id) || !ids.Add(art.Id))
                    throw new ArgumentException("Missing or duplicate artwork ID.", nameof(artworks));
                results.Add(Count(art));
            }

            results.Sort((x, y) => StringComparer.Ordinal.Compare(x.ArtworkId, y.ArtworkId));
            return (status, results.AsReadOnly());
        }

        private static Yield Count(Artwork art)
        {
            if (art.Recipe == null || art.Recipe.Count == 0 || art.Stock == null)
                throw new ArgumentException("Expected a nonempty recipe and a stock snapshot.", nameof(art));

            var stock = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var row in art.Stock)
            {
                if (string.IsNullOrWhiteSpace(row.PatternId) || row.GoodSheets < 0 ||
                    !stock.TryAdd(row.PatternId, row.GoodSheets))
                    throw new ArgumentException("Invalid or duplicate stock entry.", nameof(art));
            }

            var required = new HashSet<string>(StringComparer.Ordinal);
            var limits = new List<string>();
            long minimum = long.MaxValue;
            foreach (var row in art.Recipe)
            {
                if (string.IsNullOrWhiteSpace(row.PatternId) || row.PerBox <= 0 ||
                    !required.Add(row.PatternId))
                    throw new ArgumentException("Invalid or duplicate recipe entry.", nameof(art));

                // Missing stock defaults to zero. Division stays in [0, long.MaxValue].
                stock.TryGetValue(row.PatternId, out long sheets);
                long sets = sheets / row.PerBox;
                if (sets < minimum)
                {
                    minimum = sets;
                    limits.Clear();
                }
                if (sets == minimum) limits.Add(row.PatternId);
            }

            limits.Sort(StringComparer.Ordinal);
            return new Yield(art.Id, minimum, limits);
        }
    }
}
