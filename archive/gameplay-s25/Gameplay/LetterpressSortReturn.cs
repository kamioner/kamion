using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class LetterpressSortReturn
    {
        public readonly struct Stock
        {
            public readonly string CaseId, Symbol;
            public readonly long Expected, Actual;

            public Stock(string caseId, string symbol, long expected, long actual)
            {
                CaseId = caseId;
                Symbol = symbol;
                Expected = expected;
                Actual = actual;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string Symbol, string From, string To, long Count)> Moves { get; }
            public IReadOnlyList<(string CaseId, string Symbol, long Count)> Shortages { get; }
            public IReadOnlyList<(string CaseId, string Symbol, long Count)> Surpluses { get; }

            internal Plan(List<(string, string, string, long)> moves,
                List<(string, string, long)> shortages, List<(string, string, long)> surpluses)
            {
                Moves = moves.AsReadOnly();
                Shortages = shortages.AsReadOnly();
                Surpluses = surpluses.AsReadOnly();
            }
        }

        // One row defines both counts for a case/symbol pair. O(n log n) time, O(n) space.
        public static (CargoFit.Verdict Status, Plan Plan) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Stock> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var seen = new HashSet<(string, string)>();
            foreach (var row in stock)
            {
                if (string.IsNullOrWhiteSpace(row.CaseId) || string.IsNullOrWhiteSpace(row.Symbol))
                    throw new ArgumentException("Missing case ID or symbol.", nameof(stock));
                if (row.Expected < 0 || row.Actual < 0)
                    throw new ArgumentOutOfRangeException(nameof(stock));
                if (!seen.Add((row.CaseId, row.Symbol)))
                    throw new ArgumentException("Duplicate case and symbol.", nameof(stock));
            }

            var moves = new List<(string, string, string, long)>();
            var shortages = new List<(string, string, long)>();
            var surpluses = new List<(string, string, long)>();
            var groups = stock.OrderBy(r => r.Symbol, StringComparer.Ordinal)
                .ThenBy(r => r.CaseId, StringComparer.Ordinal)
                .GroupBy(r => r.Symbol, StringComparer.Ordinal);

            foreach (var group in groups)
            {
                // Differences fit in long. Never sum counts across cases.
                var sources = group.Where(r => r.Actual > r.Expected)
                    .Select(r => (r.CaseId, Count: r.Actual - r.Expected)).ToArray();
                int i = 0;
                foreach (var target in group)
                {
                    long need = target.Expected - target.Actual;
                    while (need > 0 && i < sources.Length)
                    {
                        ref var source = ref sources[i];
                        long count = Math.Min(need, source.Count);
                        moves.Add((group.Key, source.CaseId, target.CaseId, count));
                        need -= count;
                        source.Count -= count;
                        if (source.Count == 0) i++;
                    }
                    if (need > 0) shortages.Add((target.CaseId, group.Key, need));
                }
                for (; i < sources.Length; i++)
                    surpluses.Add((sources[i].CaseId, group.Key, sources[i].Count));
            }
            return (fit.Status, new Plan(moves, shortages, surpluses));
        }
    }
}
