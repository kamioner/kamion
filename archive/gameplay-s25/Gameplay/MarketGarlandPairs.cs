using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MarketGarlandPairs
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly int FrontMm;
            public readonly string ConnectorId;
            public readonly long Quantity;

            public Lot(string id, int frontMm, string connectorId, long quantity)
            {
                Id = id;
                FrontMm = frontMm;
                ConnectorId = connectorId;
                Quantity = quantity;
            }
        }

        public sealed class Result
        {
            public long Pairs { get; }
            public IReadOnlyList<(int FrontMm, string ConnectorId, long Pairs, long Remaining)> Kinds { get; }

            internal Result(long pairs, List<(int, string, long, long)> kinds)
            {
                Pairs = pairs;
                Kinds = kinds.AsReadOnly();
            }
        }

        // Invalid inventory throws. A valid but infeasible inventory has zero pairs.
        public static (CargoFit.Verdict Status, Result Inventory) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);
            if (lots == null)
                throw new ArgumentNullException(nameof(lots));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<(int FrontMm, string ConnectorId), long>();
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id) ||
                    string.IsNullOrWhiteSpace(lot.ConnectorId))
                    throw new ArgumentException("Expected unique lot IDs and nonblank connector IDs.", nameof(lots));
                if (lot.FrontMm <= 0 || lot.Quantity < 0)
                    throw new ArgumentOutOfRangeException(nameof(lots));

                var key = (lot.FrontMm, lot.ConnectorId);
                counts.TryGetValue(key, out long previous);
                counts[key] = checked(previous + lot.Quantity);
            }

            var keys = new List<(int FrontMm, string ConnectorId)>(counts.Keys);
            keys.Sort((a, b) => a.FrontMm != b.FrontMm
                ? a.FrontMm.CompareTo(b.FrontMm)
                : StringComparer.Ordinal.Compare(a.ConnectorId, b.ConnectorId));

            long total = 0;
            var kinds = new List<(int, string, long, long)>(keys.Count);
            foreach (var key in keys)
            {
                long count = counts[key];
                total = checked(total + count / 2);
                kinds.Add((key.FrontMm, key.ConnectorId, count / 2, count % 2));
            }
            return (status, new Result(total, kinds));
        }
    }
}
