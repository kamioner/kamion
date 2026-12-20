using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressPrintBundles
    {
        public sealed class Plan
        {
            public IReadOnlyList<(string Id, string Pattern, long Copies)> Issued { get; }
            public IReadOnlyList<(string Id, string Pattern, long Copies)> Refused { get; }
            public IReadOnlyDictionary<string, long> Remaining { get; }

            internal Plan(List<(string, string, long)> issued, List<(string, string, long)> refused,
                SortedDictionary<string, long> remaining)
            {
                Issued = issued.AsReadOnly();
                Refused = refused.AsReadOnly();
                Remaining = new System.Collections.ObjectModel.ReadOnlyDictionary<string, long>(remaining);
            }
        }

        // Each stock row defines one pattern, including patterns with zero good copies.
        public static (CargoFit.Verdict Status, Plan Plan) Allocate(CargoFit.Feature? declared,
            IReadOnlyList<(string Pattern, long GoodCopies)> stock,
            IReadOnlyList<(string Id, string Pattern, long Copies)> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var row in stock)
            {
                if (string.IsNullOrWhiteSpace(row.Pattern) || row.GoodCopies < 0)
                    throw new ArgumentException("Expected a pattern and nonnegative stock.", nameof(stock));
                remaining.Add(row.Pattern, row.GoodCopies);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var issued = new List<(string, string, long)>();
            var refused = new List<(string, string, long)>();
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.Id) || !seen.Add(order.Id))
                    throw new ArgumentException("Missing or duplicate order ID.", nameof(orders));
                if (order.Copies <= 0 || string.IsNullOrWhiteSpace(order.Pattern) ||
                    !remaining.TryGetValue(order.Pattern, out long available))
                    throw new ArgumentException("Expected positive demand for a known pattern.", nameof(orders));

                if (order.Copies > available)
                {
                    refused.Add(order);
                    continue;
                }

                remaining[order.Pattern] = checked(available - order.Copies);
                issued.Add(order);
            }

            return (fit.Status, new Plan(issued, refused, remaining));
        }
    }
}
