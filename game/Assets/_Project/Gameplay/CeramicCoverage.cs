using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicCoverage
    {
        public enum Outcome { NotCalculated, InvalidData, Covered, NeedsCartons, NoSolution }

        public readonly struct Variant
        {
            public readonly string ProductId, ShadeId, CaliberId;

            public Variant(string productId, string shadeId, string caliberId)
            {
                ProductId = productId;
                ShadeId = shadeId;
                CaliberId = caliberId;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(ProductId)
                && !string.IsNullOrWhiteSpace(ShadeId) && !string.IsNullOrWhiteSpace(CaliberId);

            internal bool Matches(Variant other) => ProductId == other.ProductId
                && ShadeId == other.ShadeId && CaliberId == other.CaliberId;
        }

        // Snapshot of one lot. Damaged pieces have already been excluded.
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly Variant Tile;
            public readonly long GoodPieces;

            public Lot(string id, Variant tile, long goodPieces)
            {
                Id = id;
                Tile = tile;
                GoodPieces = goodPieces;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly long AvailableMm2, MissingMm2;
            public readonly long? AdditionalCartons;

            internal Result(CargoFit.Verdict fit, Outcome status, long available = 0,
                long missing = 0, long? cartons = null)
            {
                Fit = fit;
                Status = status;
                AvailableMm2 = available;
                MissingMm2 = missing;
                AdditionalCartons = cartons;
            }
        }

        public static Result Check(CargoFit.Feature? declared, Variant sample, int widthMm,
            int heightMm, int piecesPerCarton, long requiredMm2, IReadOnlyList<Lot> stock,
            bool canOrder = true)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotCalculated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (!sample.Valid || widthMm <= 0 || heightMm <= 0 || piecesPerCarton <= 0
                || requiredMm2 < 0 || stock == null)
                return invalid;

            long pieceArea = (long)widthMm * heightMm;
            long available = 0;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lot in stock)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id)
                    || !lot.Tile.Valid || lot.GoodPieces < 0)
                    return invalid;
                if (!sample.Matches(lot.Tile)) continue;
                if (lot.GoodPieces > (long.MaxValue - available) / pieceArea)
                    return invalid;
                available += lot.GoodPieces * pieceArea;
            }

            long missing = Math.Max(0L, requiredMm2 - available);
            if (missing == 0) return new Result(fit, Outcome.Covered, available, 0, 0);
            if (!canOrder) return new Result(fit, Outcome.NoSolution, available, missing);

            // Divide in stages to avoid overflowing either carton area or a rounded numerator.
            long cartons = 1 + (missing - 1) / pieceArea / piecesPerCarton;
            return new Result(fit, Outcome.NeedsCartons, available, missing, cartons);
        }
    }
}
