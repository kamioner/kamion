using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleConsign
    {
        public enum Kind { Issue, Sale, Return }

        public readonly struct Operation
        {
            public readonly string Id, Stall, Variant;
            public readonly long Minute, Units;
            public readonly Kind Action;

            public Operation(string id, long minute, string stall, string variant, Kind action, long units)
            {
                Id = id;
                Minute = minute;
                Stall = stall;
                Variant = variant;
                Action = action;
                Units = units;
            }
        }

        public sealed class Result
        {
            // Only visited pairs are listed, including zero balances. Absent pairs start at zero.
            public IReadOnlyList<(string Stall, string Variant, long Units)> Balances { get; }
            public Operation? Rejected { get; }

            internal Result(Dictionary<(string Stall, string Variant), long> stock, Operation? rejected)
            {
                var rows = new List<(string Stall, string Variant, long Units)>(stock.Count);
                foreach (var pair in stock)
                    rows.Add((pair.Key.Stall, pair.Key.Variant, pair.Value));
                rows.Sort((a, b) =>
                {
                    int order = string.CompareOrdinal(a.Stall, b.Stall);
                    return order != 0 ? order : string.CompareOrdinal(a.Variant, b.Variant);
                });
                Balances = rows.AsReadOnly();
                Rejected = rejected;
            }
        }

        // Invalid declarations/events throw ArgumentException, unrepresentable stock throws
        // OverflowException. A shortage is a valid result with the last accepted balances.
        public static (CargoFit.Verdict Status, Result Calculation) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stalls,
            IReadOnlyList<string> variants, IReadOnlyList<Operation> operations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var stallIds = Definitions(stalls, nameof(stalls));
            var variantIds = Definitions(variants, nameof(variants));
            if (operations == null) throw new ArgumentNullException(nameof(operations));

            // Validate even the suffix after a possible shortage. Equal minutes retain input order.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var op in operations)
            {
                if (string.IsNullOrWhiteSpace(op.Id) || !ids.Add(op.Id) ||
                    !stallIds.Contains(op.Stall) || !variantIds.Contains(op.Variant) ||
                    op.Minute < previous || op.Units <= 0 ||
                    (op.Action != Kind.Issue && op.Action != Kind.Sale && op.Action != Kind.Return))
                    throw new ArgumentException("Invalid consignment operation: " + op.Id, nameof(operations));
                previous = op.Minute;
            }

            var stock = new Dictionary<(string Stall, string Variant), long>();
            foreach (var op in operations)
            {
                var key = (op.Stall, op.Variant);
                stock.TryGetValue(key, out long units);
                if (op.Action != Kind.Issue && op.Units > units)
                    return (fit.Status, new Result(stock, op));

                stock[key] = op.Action == Kind.Issue ? checked(units + op.Units) : units - op.Units;
            }
            return (fit.Status, new Result(stock, null));
        }

        private static HashSet<string> Definitions(IReadOnlyList<string> values, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in values)
                if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                    throw new ArgumentException("Empty or duplicate ID.", name);
            return ids;
        }
    }
}
