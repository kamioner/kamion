using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptLotVariance
    {
        public readonly struct Line
        {
            public readonly string ProductId;
            public readonly string LotId;
            public readonly long Cartons;

            public Line(string productId, string lotId, long cartons)
            {
                ProductId = productId;
                LotId = lotId;
                Cartons = cartons;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyList<Line> Shortages { get; }
            public IReadOnlyList<Line> Surpluses { get; }

            internal Result(CargoFit.Verdict status, List<Line> shortages, List<Line> surpluses)
            {
                Status = status;
                Shortages = shortages.AsReadOnly();
                Surpluses = surpluses.AsReadOnly();
            }
        }

        // Separate sums prevent cancellation from hiding an overflow on either side.
        private sealed class Totals
        {
            public long Expected;
            public long Received;
        }

        private static int CompareKeys((string Product, string Lot) left, (string Product, string Lot) right)
        {
            int product = StringComparer.Ordinal.Compare(left.Product, right.Product);
            return product != 0 ? product : StringComparer.Ordinal.Compare(left.Lot, right.Lot);
        }

        // Status describes cargo fit only. Empty lists indicate a match only when Compatible.
        public static Result Compare(CargoFit.Feature? declared, IReadOnlyList<Line> specification,
            IReadOnlyList<Line> receipt)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var shortages = new List<Line>();
            var surpluses = new List<Line>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, shortages, surpluses);

            var totals = new SortedDictionary<(string Product, string Lot), Totals>(
                Comparer<(string, string)>.Create(CompareKeys));
            Add(specification, nameof(specification), true);
            Add(receipt, nameof(receipt), false);

            foreach (var pair in totals)
            {
                long difference = pair.Value.Expected - pair.Value.Received;
                if (difference == 0) continue;
                var target = difference > 0 ? shortages : surpluses;
                target.Add(new Line(pair.Key.Product, pair.Key.Lot, Math.Abs(difference)));
            }
            return new Result(status, shortages, surpluses);

            void Add(IReadOnlyList<Line> lines, string parameter, bool expected)
            {
                if (lines == null) throw new ArgumentNullException(parameter);
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line.ProductId) || string.IsNullOrWhiteSpace(line.LotId))
                        throw new ArgumentException("Product and lot IDs are required.", parameter);
                    if (line.Cartons <= 0)
                        throw new ArgumentOutOfRangeException(parameter, "Cartons must be positive.");

                    var key = (line.ProductId, line.LotId);
                    if (!totals.TryGetValue(key, out var sum))
                        totals.Add(key, sum = new Totals());
                    checked
                    {
                        if (expected) sum.Expected += line.Cartons;
                        else sum.Received += line.Cartons;
                    }
                }
            }
        }
    }
}
