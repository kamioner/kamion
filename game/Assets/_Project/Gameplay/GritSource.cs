using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritSource
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        public struct Depot
        {
            public string Id;
            public long StockKg, ReservedKg;
            public long OpenMinute, CloseMinute;
            public long ToDepotMinutes, QueueMinutes, ServiceMinutes, ToBaseMinutes;
        }

        // ETA is the absolute simulation minute at the base. Only Selected carries a plan.
        public static (Status Status, string Id, long? EtaMinute) Select(
            CargoFit.Feature? declared, long nowMinute, long requiredKg, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null, null);

            if (nowMinute < 0 || requiredKg <= 0 || depots == null)
                return (Status.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestEta = long.MaxValue;
            foreach (var depot in depots)
            {
                if (string.IsNullOrWhiteSpace(depot.Id) || depot.Id != depot.Id.Trim() ||
                    !ids.Add(depot.Id) || depot.ReservedKg < 0 || depot.StockKg < depot.ReservedKg ||
                    depot.OpenMinute < 0 || depot.CloseMinute <= depot.OpenMinute ||
                    depot.ToDepotMinutes < 0 || depot.QueueMinutes < 0 ||
                    depot.ServiceMinutes < 0 || depot.ToBaseMinutes < 0)
                    return (Status.InvalidInput, null, null);

                if (depot.StockKg - depot.ReservedKg < requiredKg) continue;

                long eta;
                try
                {
                    checked
                    {
                        long arrival = nowMinute + depot.ToDepotMinutes;
                        long start = Math.Max(arrival, depot.OpenMinute) + depot.QueueMinutes;
                        if (start >= depot.CloseMinute) continue;
                        long finish = start + depot.ServiceMinutes;
                        if (finish > depot.CloseMinute) continue;
                        eta = finish + depot.ToBaseMinutes;
                    }
                }
                catch (OverflowException)
                {
                    return (Status.InvalidInput, null, null);
                }

                if (bestId == null || eta < bestEta ||
                    (eta == bestEta && string.CompareOrdinal(depot.Id, bestId) < 0))
                {
                    bestId = depot.Id;
                    bestEta = eta;
                }
            }

            if (bestId == null) return (Status.NoSolution, null, null);
            return (Status.Selected, bestId, bestEta);
        }
    }
}
