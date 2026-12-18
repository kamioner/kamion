using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomStops
    {
        public enum Outcome { InvalidData, Feasible, Infeasible }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StopId;

            public Pallet(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome? Status;
            public readonly IReadOnlyList<(string Blocker, string Blocked)> Pairs;

            internal Result(CargoFit.Verdict fit, Outcome? status = null,
                IReadOnlyList<(string, string)> pairs = null)
            {
                Fit = fit;
                Status = status;
                Pairs = pairs;
            }
        }

        // Fenwick tree of earlier positions by stop rank, reset between rows.
        private static bool PairCountFits(IReadOnlyList<Pallet[]> rows, Dictionary<string, int> order)
        {
            var tree = new int[order.Count];
            long count = 0;
            foreach (var row in rows)
            {
                for (int i = 0; i < row.Length; i++)
                {
                    int rank = order[row[i].StopId];
                    int later = i;
                    for (int k = rank; k >= 0; k = (k & (k + 1)) - 1)
                        later -= tree[k];
                    count += later;
                    if (count > int.MaxValue) return false;
                    for (int k = rank; k < tree.Length; k |= k + 1)
                        tree[k]++;
                }
                foreach (var pallet in row)
                    for (int k = order[pallet.StopId]; k < tree.Length; k |= k + 1)
                        tree[k] = 0;
            }
            return true;
        }

        // Rows start at the doors. A blocked plan requires moving cargo out of order.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<Pallet[]> rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (stops == null || rows == null) return invalid;
            var order = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                string stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop) || !order.TryAdd(stop, i)) return invalid;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (row == null) return invalid;
                foreach (var pallet in row)
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.StopId) || !order.ContainsKey(pallet.StopId))
                        return invalid;
            }

            // Avoid materializing billions of pairs before discovering a Count overflow.
            if ((long)ids.Count * (ids.Count - 1) / 2 > int.MaxValue &&
                !PairCountFits(rows, order)) return invalid;

            var pairs = new List<(string Blocker, string Blocked)>();
            foreach (var row in rows)
            {
                int latest = -1;
                for (int i = 0; i < row.Length; i++)
                {
                    int stop = order[row[i].StopId];
                    if (stop >= latest)
                    {
                        latest = stop;
                        continue;
                    }
                    for (int j = 0; j < i; j++)
                        if (order[row[j].StopId] > stop)
                            pairs.Add((row[j].Id, row[i].Id));
                }
            }

            pairs.Sort((a, b) =>
            {
                int byBlocker = string.CompareOrdinal(a.Blocker, b.Blocker);
                return byBlocker != 0 ? byBlocker : string.CompareOrdinal(a.Blocked, b.Blocked);
            });
            return new Result(fit, pairs.Count == 0 ? Outcome.Feasible : Outcome.Infeasible,
                pairs.AsReadOnly());
        }
    }
}
