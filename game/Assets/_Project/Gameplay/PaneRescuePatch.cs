using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescuePatch
    {
        public readonly struct Piece
        {
            public readonly string Id;
            public readonly int WidthMm;

            public Piece(string id, int widthMm)
            {
                Id = id;
                WidthMm = widthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(Piece Opening, Piece Cover)> Matches { get; }
            public IReadOnlyList<Piece> Uncovered { get; }

            internal Plan(List<(Piece, Piece)> matches, List<Piece> uncovered)
            {
                Matches = matches.AsReadOnly();
                Uncovered = uncovered.AsReadOnly();
            }
        }

        // Jedna wspólna wysokość. ID są unikalne osobno dla otworów i osłon.
        // Braki należą do planu. Błędne definicje zgłaszają ArgumentException.
        public static (CargoFit.Verdict Status, Plan Result) Assign(
            CargoFit.Feature? declared, int heightMm,
            IReadOnlyList<Piece> openings, IReadOnlyList<Piece> covers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (heightMm <= 0) throw new ArgumentOutOfRangeException(nameof(heightMm));
            var holes = CopyValidated(openings, nameof(openings));
            var stock = CopyValidated(covers, nameof(covers));
            holes.Sort((a, b) => a.WidthMm != b.WidthMm
                ? b.WidthMm.CompareTo(a.WidthMm) : string.CompareOrdinal(a.Id, b.Id));
            stock.Sort((a, b) => a.WidthMm != b.WidthMm
                ? a.WidthMm.CompareTo(b.WidthMm) : string.CompareOrdinal(a.Id, b.Id));

            var matches = new List<(Piece, Piece)>();
            var uncovered = new List<Piece>();
            var eligible = new Stack<Piece>();
            int remaining = stock.Count;
            foreach (var hole in holes)
            {
                // Próg maleje. Nowe osłony są węższe, a przy remisie na szczyt trafia najmniejsze ID.
                while (remaining > 0 && stock[remaining - 1].WidthMm >= hole.WidthMm)
                    eligible.Push(stock[--remaining]);

                if (eligible.Count == 0) uncovered.Add(hole);
                else matches.Add((hole, eligible.Pop()));
            }
            return (fit.Status, new Plan(matches, uncovered));
        }

        private static List<Piece> CopyValidated(IReadOnlyList<Piece> items, string name)
        {
            if (items == null) throw new ArgumentNullException(name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Piece>(items.Count);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Puste lub powtórzone ID.", name);
                if (item.WidthMm <= 0)
                    throw new ArgumentOutOfRangeException(name, "Szerokość musi być dodatnia.");
                copy.Add(item);
            }
            return copy;
        }
    }
}
