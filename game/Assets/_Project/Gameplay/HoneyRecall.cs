using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyRecall
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NothingToCollect, Ready }

        public readonly struct Movement
        {
            public readonly string StoreId;
            public readonly string BatchCode;
            public readonly long Units;

            public Movement(string storeId, string batchCode, long units)
            {
                StoreId = storeId;
                BatchCode = batchCode;
                Units = units;
            }
        }

        public readonly struct StoreBalance
        {
            public readonly string StoreId;
            public readonly long ToCollect;
            public readonly long ExcessReturns;

            internal StoreBalance(string storeId, long delivered, long returned)
            {
                StoreId = storeId;
                ToCollect = Math.Max(0L, delivered - returned);
                ExcessReturns = Math.Max(0L, returned - delivered);
            }
        }

        // Every defined store gets a row, even when the selected batch has no movements.
        public static (Outcome Status, IReadOnlyList<StoreBalance> Stores) Calculate(
            CargoFit.Feature? declared, string batchCode, IReadOnlyList<string> storeIds,
            IReadOnlyList<Movement> deliveries, IReadOnlyList<Movement> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<StoreBalance>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible, empty);

            if (string.IsNullOrWhiteSpace(batchCode) || storeIds == null)
                return (Outcome.InvalidData, empty);

            var stores = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in storeIds)
                if (string.IsNullOrWhiteSpace(id) || !stores.Add(id))
                    return (Outcome.InvalidData, empty);

            if (!TrySum(deliveries, batchCode, stores, out var delivered) ||
                !TrySum(returns, batchCode, stores, out var returned))
                return (Outcome.InvalidData, empty);

            var rows = new List<StoreBalance>(stores.Count);
            var status = Outcome.NothingToCollect;
            foreach (var id in stores)
            {
                delivered.TryGetValue(id, out var incoming);
                returned.TryGetValue(id, out var outgoing);
                var row = new StoreBalance(id, incoming, outgoing);
                if (row.ToCollect > 0) status = Outcome.Ready;
                rows.Add(row);
            }
            return (status, rows.AsReadOnly());
        }

        private static bool TrySum(IReadOnlyList<Movement> events, string batchCode,
            SortedSet<string> stores, out Dictionary<string, long> totals)
        {
            totals = new Dictionary<string, long>(StringComparer.Ordinal);
            if (events == null) return false;
            foreach (var item in events)
            {
                if (string.IsNullOrWhiteSpace(item.StoreId) || !stores.Contains(item.StoreId) ||
                    string.IsNullOrWhiteSpace(item.BatchCode) || item.Units <= 0)
                    return false;

                if (item.BatchCode != batchCode) continue;
                totals.TryGetValue(item.StoreId, out var previous);
                if (item.Units > long.MaxValue - previous) return false;
                totals[item.StoreId] = previous + item.Units;
            }
            return true;
        }
    }
}
