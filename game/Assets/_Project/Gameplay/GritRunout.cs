using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritRunout
    {
        public readonly struct Depot
        {
            public readonly string Id;
            public readonly long StockKg, ReserveKg, KgPerMinute;

            public Depot(string id, long stockKg, long reserveKg, long kgPerMinute)
            {
                Id = id;
                StockKg = stockKg;
                ReserveKg = reserveKg;
                KgPerMinute = kgPerMinute;
            }
        }

        public enum Outcome { Unknown, Incompatible, InvalidInput, NoThreat, Threat }

        // All stocks refer to minute zero. A null minute means the depot stays safe.
        public static (Outcome Status, IReadOnlyDictionary<string, long?> Minutes,
            string FirstId, long? FirstMinute) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);
            if (depots == null)
                return (Outcome.InvalidInput, null, null, null);

            var minutes = new Dictionary<string, long?>(StringComparer.Ordinal);
            string firstId = null;
            long? firstMinute = null;
            foreach (var depot in depots)
            {
                if (string.IsNullOrWhiteSpace(depot.Id) || depot.Id != depot.Id.Trim() ||
                    minutes.ContainsKey(depot.Id) || depot.StockKg < 0 ||
                    depot.ReserveKg < 0 || depot.KgPerMinute < 0)
                    return (Outcome.InvalidInput, null, null, null);

                long? minute = null;
                if (depot.StockKg < depot.ReserveKg)
                    minute = 0;
                else if (depot.KgPerMinute > 0)
                {
                    // Equality is still safe. Skip all full minutes covered by the surplus.
                    long safeMinutes = (depot.StockKg - depot.ReserveKg) / depot.KgPerMinute;
                    if (safeMinutes == long.MaxValue)
                        return (Outcome.InvalidInput, null, null, null);
                    minute = safeMinutes + 1;
                }

                minutes.Add(depot.Id, minute);
                if (minute.HasValue && (!firstMinute.HasValue || minute < firstMinute ||
                    (minute == firstMinute && string.CompareOrdinal(depot.Id, firstId) < 0)))
                {
                    firstId = depot.Id;
                    firstMinute = minute;
                }
            }

            return (firstMinute.HasValue ? Outcome.Threat : Outcome.NoThreat,
                minutes, firstId, firstMinute);
        }
    }
}
