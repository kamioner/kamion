using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleInsert
    {
        public enum Outcome { InvalidData, NoMatch, Selected }

        public readonly struct Insert
        {
            public readonly string Id;
            public readonly int DiameterMm, HeightMm, BurnMinutes, PriceGrosz, Stock;

            public Insert(string id, int diameterMm, int heightMm, int burnMinutes, int priceGrosz, int stock)
            {
                Id = id;
                DiameterMm = diameterMm;
                HeightMm = heightMm;
                BurnMinutes = burnMinutes;
                PriceGrosz = priceGrosz;
                Stock = stock;
            }
        }

        // Stock belongs to each definition. A null outcome means CargoFit blocked selection.
        public static (CargoFit.Verdict Verdict, Outcome? Status, Insert? Choice) Select(
            CargoFit.Feature? declared, int openingDiameterMm, int underLidHeightMm,
            int totalDiameterClearanceMm, int totalHeightClearanceMm, IReadOnlyList<Insert> inserts)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (inserts == null || openingDiameterMm <= 0 || underLidHeightMm <= 0 ||
                totalDiameterClearanceMm < 0 || totalHeightClearanceMm < 0)
                return (verdict, Outcome.InvalidData, null);

            // Positive dimensions minus nonnegative totals stay in Int32 even at the limits.
            int maxDiameter = openingDiameterMm - totalDiameterClearanceMm;
            int maxHeight = underLidHeightMm - totalHeightClearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Insert? best = null;
            foreach (var item in inserts)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.DiameterMm <= 0 || item.HeightMm <= 0 || item.BurnMinutes <= 0 ||
                    item.PriceGrosz < 0 || item.Stock < 0)
                    return (verdict, Outcome.InvalidData, null);

                if (item.Stock == 0 || item.DiameterMm > maxDiameter || item.HeightMm > maxHeight)
                    continue;

                if (!best.HasValue || Better(item, best.Value))
                    best = item;
            }

            return (verdict, best.HasValue ? Outcome.Selected : Outcome.NoMatch, best);
        }

        private static bool Better(Insert item, Insert current)
        {
            if (item.BurnMinutes != current.BurnMinutes)
                return item.BurnMinutes > current.BurnMinutes;
            if (item.PriceGrosz != current.PriceGrosz)
                return item.PriceGrosz < current.PriceGrosz;
            return string.CompareOrdinal(item.Id, current.Id) < 0;
        }
    }
}
