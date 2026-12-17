using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletExitBlockers
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Compatible }

        // Millimetres from the rear left corner. Positive Y points into the trailer.
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int X, Y, Width, Depth;

            public Pallet(string id, int x, int y, int width, int depth)
            {
                Id = id;
                X = x;
                Y = y;
                Width = width;
                Depth = depth;
            }

            internal long Right => (long)X + Width;
            internal long End => (long)Y + Depth;
            internal bool SharesWidth(Pallet other) => X < other.Right && other.X < Right;
        }

        // Only Compatible has a meaningful list. An empty list then means a clear exit.
        public static (Status State, IReadOnlyList<string> Ids) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm,
            IReadOnlyList<Pallet> occupied, string targetId)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    Array.Empty<string>());

            var invalid = (Status.InvalidInput, Array.Empty<string>());
            if (widthMm <= 0 || depthMm <= 0 || occupied == null || string.IsNullOrWhiteSpace(targetId))
                return invalid;

            int targetIndex = -1;
            for (int i = 0; i < occupied.Count; i++)
            {
                var p = occupied[i];
                if (string.IsNullOrWhiteSpace(p.Id) || p.X < 0 || p.Y < 0 ||
                    p.Width <= 0 || p.Depth <= 0 || p.Right > widthMm || p.End > depthMm)
                    return invalid;

                for (int j = 0; j < i; j++)
                {
                    var q = occupied[j];
                    if (p.Id == q.Id || (p.SharesWidth(q) && p.Y < q.End && q.Y < p.End))
                        return invalid;
                }
                if (p.Id == targetId) targetIndex = i;
            }
            if (targetIndex < 0) return invalid;

            var target = occupied[targetIndex];
            var blockers = new List<Pallet>();
            foreach (var p in occupied)
                if (p.End <= target.Y && p.SharesWidth(target))
                    blockers.Add(p);

            blockers.Sort((a, b) => a.Y == b.Y ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            return (Status.Compatible, blockers.ConvertAll(p => p.Id).AsReadOnly());
        }
    }
}
