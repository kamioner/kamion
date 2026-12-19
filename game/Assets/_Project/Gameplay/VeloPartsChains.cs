using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsChains
    {
        public readonly struct Stock
        {
            public readonly string Id;
            public readonly string CompatibilityId;
            public readonly int Count;

            public Stock(string id, string compatibilityId, int count)
            {
                Id = id;
                CompatibilityId = compatibilityId;
                Count = count;
            }
        }

        // Each roll counts chain links. Each connector lot counts separate quick links.
        // Null means cargo rejected or unknown, zero means insufficient compatible stock.
        public static (CargoFit.Verdict Status, long? Kits) Calculate(
            CargoFit.Feature? declared, string compatibilityId, int finishedLinks,
            IReadOnlyList<Stock> rolls, IReadOnlyList<Stock> connectors)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            ValidateId(compatibilityId, nameof(compatibilityId));
            if (finishedLinks < 2) throw new ArgumentOutOfRangeException(nameof(finishedLinks));

            long chains = CountUnits(rolls, compatibilityId, finishedLinks - 1, nameof(rolls));
            long clips = CountUnits(connectors, compatibilityId, 1, nameof(connectors));
            return (status, Math.Min(chains, clips));
        }

        private static long CountUnits(IReadOnlyList<Stock> stock, string compatibilityId,
            int unitSize, string parameter)
        {
            if (stock == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var item in stock)
            {
                ValidateId(item.Id, parameter);
                ValidateId(item.CompatibilityId, parameter);
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate stock ID.", parameter);
                if (item.Count < 0) throw new ArgumentOutOfRangeException(parameter);

                // Divide before summing so two short rolls cannot supply one chain.
                if (string.Equals(item.CompatibilityId, compatibilityId, StringComparison.Ordinal))
                    total = checked(total + item.Count / unitSize);
            }
            return total;
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", parameter);
        }
    }
}
