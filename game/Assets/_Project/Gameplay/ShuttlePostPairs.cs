using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttlePostPairs
    {
        public readonly struct Stock
        {
            public readonly string StandardId;
            public readonly int Left, Right, Bases;

            public Stock(string standardId, int left, int right, int bases)
            {
                StandardId = standardId;
                Left = left;
                Right = right;
                Bases = bases;
            }
        }

        public sealed class Result
        {
            public long Courts { get; }
            public bool Feasible => Courts > 0;
            public IReadOnlyList<(int Courts, Stock Remaining)> ByStandard { get; }

            internal Result(long courts, List<(int Courts, Stock Remaining)> rows)
            {
                Courts = courts;
                ByStandard = rows.AsReadOnly();
            }
        }

        // One inventory row per mounting standard. A valid empty inventory yields zero courts.
        public static (CargoFit.Verdict Verdict, Result Plan) Match(
            CargoFit.Feature? declared, IReadOnlyList<Stock> inventory)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new List<(int Courts, Stock Remaining)>(inventory.Count);
            long total = 0;
            foreach (var item in inventory)
            {
                string id = item.StandardId;
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                    throw new ArgumentException("Expected a unique, trimmed standard ID.", nameof(inventory));
                if (item.Left < 0 || item.Right < 0 || item.Bases < 0)
                    throw new ArgumentOutOfRangeException(nameof(inventory), "Negative stock.");

                // Dividing first keeps twice the court count within the original base count.
                int courts = Math.Min(Math.Min(item.Left, item.Right), item.Bases / 2);
                total = checked(total + courts);
                rows.Add((courts, new Stock(id, item.Left - courts, item.Right - courts,
                    item.Bases - 2 * courts)));
            }

            rows.Sort((a, b) => string.CompareOrdinal(a.Remaining.StandardId, b.Remaining.StandardId));
            return (verdict, new Result(total, rows));
        }
    }
}
