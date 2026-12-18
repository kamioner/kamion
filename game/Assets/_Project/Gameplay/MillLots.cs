using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class MillLots
    {
        public sealed class Result
        {
            // Null means no single matching lot could cover the order.
            public string LotId { get; }
            public IReadOnlyDictionary<string, int> Remaining { get; }

            internal Result(string lotId, Dictionary<string, int> remaining)
            {
                LotId = lotId;
                Remaining = new ReadOnlyDictionary<string, int>(remaining);
            }
        }

        public static (CargoFit.Verdict Status, Result Allocation) Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string LotId, string ShadeId, string FormatId, int Reams)> stock,
            string shadeId, string formatId, int requiredReams)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            ValidateId(shadeId, nameof(shadeId));
            ValidateId(formatId, nameof(formatId));
            if (requiredReams <= 0) throw new ArgumentOutOfRangeException(nameof(requiredReams));

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            string best = null;
            foreach (var (id, shade, format, reams) in stock)
            {
                ValidateId(id, nameof(stock));
                ValidateId(shade, nameof(stock));
                ValidateId(format, nameof(stock));
                if (reams < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                if (remaining.ContainsKey(id))
                    throw new ArgumentException("Duplicate lot ID.", nameof(stock));
                remaining.Add(id, reams);

                if (shade != shadeId || format != formatId || reams < requiredReams) continue;
                if (best == null || reams < remaining[best] ||
                    (reams == remaining[best] && string.CompareOrdinal(id, best) < 0))
                    best = id;
            }

            if (best != null) remaining[best] = checked(remaining[best] - requiredReams);
            return (status, new Result(best, remaining));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.", parameter);
        }
    }
}
