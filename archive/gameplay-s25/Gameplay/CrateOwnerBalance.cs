using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateOwnerBalance
    {
        // One signed opening per group. Negative balances carry over excess returns.
        // Movements are point events in simulation seconds, including the snapshot second.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string Owner, string Type, long Debt, long Overpayment)> Rows)
            Calculate(CargoFit.Feature? declared, long asOfSecond,
                IReadOnlyList<(string Owner, string Type, long Balance)> opening,
                IReadOnlyList<(string Owner, string Type, long Second, bool IsReturn, long Count)> moves)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<(string, string, long, long)>());

            if (asOfSecond < 0) throw new ArgumentOutOfRangeException(nameof(asOfSecond));
            if (opening == null) throw new ArgumentNullException(nameof(opening));
            if (moves == null) throw new ArgumentNullException(nameof(moves));

            // Decimal holds exact integer sums even when intermediate totals exceed Int64.
            var order = Comparer<(string Owner, string Type)>.Create((a, b) =>
            {
                int owner = StringComparer.Ordinal.Compare(a.Owner, b.Owner);
                return owner != 0 ? owner : StringComparer.Ordinal.Compare(a.Type, b.Type);
            });
            var balances = new SortedDictionary<(string Owner, string Type), decimal>(order);
            foreach (var row in opening)
            {
                ValidateIds(row.Owner, row.Type);
                balances.Add((row.Owner, row.Type), row.Balance);
            }

            foreach (var move in moves)
            {
                ValidateIds(move.Owner, move.Type);
                if (move.Second < 0 || move.Count <= 0)
                    throw new ArgumentOutOfRangeException(nameof(moves));
                if (move.Second > asOfSecond) continue;

                var key = (move.Owner, move.Type);
                balances.TryGetValue(key, out decimal balance);
                balances[key] = balance + (move.IsReturn ? -move.Count : move.Count);
            }

            var rows = new List<(string, string, long, long)>(balances.Count);
            foreach (var pair in balances)
            {
                long count = checked((long)Math.Abs(pair.Value));
                rows.Add((pair.Key.Owner, pair.Key.Type, pair.Value > 0 ? count : 0,
                    pair.Value < 0 ? count : 0));
            }
            return (status, rows.AsReadOnly());
        }

        static void ValidateIds(string owner, string type)
        {
            if (string.IsNullOrWhiteSpace(owner)) throw new ArgumentException(nameof(owner));
            if (string.IsNullOrWhiteSpace(type)) throw new ArgumentException(nameof(type));
        }
    }
}
