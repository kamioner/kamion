using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessSets
    {
        // One row per recipe key. Use zero stock for an absent piece.
        public readonly struct Piece
        {
            public readonly string ColorId, KindId;
            public readonly long PerSet, Stock;

            public Piece(string colorId, string kindId, long perSet, long stock)
            {
                ColorId = colorId;
                KindId = kindId;
                PerSet = perSet;
                Stock = stock;
            }
        }

        public readonly struct Balance
        {
            public readonly string ColorId, KindId;
            public readonly long Remaining, Missing;

            internal Balance(Piece piece, long complete, long ordered)
            {
                ColorId = piece.ColorId;
                KindId = piece.KindId;
                Remaining = checked(piece.Stock - complete * piece.PerSet);
                Missing = Math.Max(0L, checked(ordered * piece.PerSet - piece.Stock));
            }
        }

        public sealed class Plan
        {
            public long CompleteSets { get; }
            public bool CanFulfill { get; }
            public IReadOnlyList<Balance> Balances { get; }

            internal Plan(long complete, long ordered, Balance[] balances)
            {
                CompleteSets = complete;
                CanFulfill = complete >= ordered;
                Balances = Array.AsReadOnly(balances);
            }
        }

        // CompleteSets uses all available stock. Missing refers only to the order.
        public static (CargoFit.Verdict Status, Plan Result) Calculate(
            CargoFit.Feature? declared, long ordered, IReadOnlyList<Piece> recipe)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (ordered < 0) throw new ArgumentOutOfRangeException(nameof(ordered));
            if (recipe == null) throw new ArgumentNullException(nameof(recipe));
            if (recipe.Count == 0) throw new ArgumentException("Empty recipe.", nameof(recipe));

            var rows = new List<Piece>(recipe.Count);
            long complete = long.MaxValue;
            foreach (var piece in recipe)
            {
                if (string.IsNullOrWhiteSpace(piece.ColorId) || string.IsNullOrWhiteSpace(piece.KindId))
                    throw new ArgumentException("Missing color or kind ID.", nameof(recipe));
                if (piece.PerSet <= 0 || piece.Stock < 0)
                    throw new ArgumentOutOfRangeException(nameof(recipe));
                complete = Math.Min(complete, piece.Stock / piece.PerSet);
                rows.Add(piece);
            }

            rows.Sort(CompareIds);
            var balances = new Balance[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0 && CompareIds(rows[i - 1], rows[i]) == 0)
                    throw new ArgumentException("Duplicate color and kind.", nameof(recipe));
                balances[i] = new Balance(rows[i], complete, ordered);
            }
            return (fit.Status, new Plan(complete, ordered, balances));
        }

        private static int CompareIds(Piece a, Piece b)
        {
            int color = string.CompareOrdinal(a.ColorId, b.ColorId);
            return color != 0 ? color : string.CompareOrdinal(a.KindId, b.KindId);
        }
    }
}
