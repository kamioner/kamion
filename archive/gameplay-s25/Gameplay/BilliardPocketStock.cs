using System;

namespace Game.Gameplay
{
    public static class BilliardPocketStock
    {
        public readonly struct Pockets
        {
            public readonly int Side;
            public readonly int Corner;

            public Pockets(int side, int corner)
            {
                Side = side;
                Corner = corner;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly int Packages;
            public readonly Pockets Remaining;
            // Shortage against the entire order, after crediting all available pockets.
            public readonly long MissingSide;
            public readonly long MissingCorner;

            internal Result(CargoFit.Verdict verdict, int packages, Pockets remaining,
                long missingSide, long missingCorner)
            {
                Verdict = verdict;
                Packages = packages;
                Remaining = remaining;
                MissingSide = missingSide;
                MissingCorner = missingCorner;
            }
        }

        // A blocked trip leaves stock untouched and does not evaluate shortages.
        public static Result Pack(string orderId, Pockets stock, Pockets perTable,
            int orderLimit, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, 0, stock, 0, 0);

            if (string.IsNullOrWhiteSpace(orderId) || orderId != orderId.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed order ID.", nameof(orderId));
            if (stock.Side < 0 || stock.Corner < 0)
                throw new ArgumentOutOfRangeException(nameof(stock));
            if (perTable.Side <= 0 || perTable.Corner <= 0)
                throw new ArgumentOutOfRangeException(nameof(perTable));
            if (orderLimit < 0)
                throw new ArgumentOutOfRangeException(nameof(orderLimit));

            int packages = Math.Min(orderLimit, Math.Min(stock.Side / perTable.Side,
                stock.Corner / perTable.Corner));
            checked
            {
                var remaining = new Pockets(stock.Side - packages * perTable.Side,
                    stock.Corner - packages * perTable.Corner);
                return new Result(verdict, packages, remaining,
                    Math.Max(0L, (long)orderLimit * perTable.Side - stock.Side),
                    Math.Max(0L, (long)orderLimit * perTable.Corner - stock.Corner));
            }
        }
    }
}
