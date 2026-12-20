using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeDepotSurplus
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        // One stock snapshot per depot for a single bike type.
        public readonly struct Depot
        {
            public readonly string Id;
            public readonly int DistanceMeters, Stock, Blocked, LocalMinimum;

            public Depot(string id, int distanceMeters, int stock, int blocked, int localMinimum)
            {
                Id = id;
                DistanceMeters = distanceMeters;
                Stock = stock;
                Blocked = blocked;
                LocalMinimum = localMinimum;
            }
        }

        // StockAfter includes blocked bikes. Only Selected carries a depot and stock.
        public static (Outcome Status, string DepotId, int? StockAfter) Select(
            CargoFit.Feature? declared, int batch, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, null, null);

            if (batch <= 0 || depots == null)
                return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Depot best = default;
            for (int i = 0; i < depots.Count; i++)
            {
                Depot d = depots[i];
                if (string.IsNullOrWhiteSpace(d.Id) || !ids.Add(d.Id) || d.DistanceMeters < 0 ||
                    d.Stock < 0 || d.Blocked < 0 || d.Blocked > d.Stock || d.LocalMinimum < 0)
                    return (Outcome.InvalidInput, null, null);

                if ((long)d.Stock - d.Blocked - d.LocalMinimum < batch)
                    continue;

                if (best.Id == null || d.DistanceMeters < best.DistanceMeters ||
                    (d.DistanceMeters == best.DistanceMeters && string.CompareOrdinal(d.Id, best.Id) < 0))
                    best = d;
            }

            if (best.Id == null)
                return (Outcome.NoSolution, null, null);

            return (Outcome.Selected, best.Id, checked(best.Stock - batch));
        }
    }
}
