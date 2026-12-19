using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingPanelLot
    {
        public readonly struct Series
        {
            public readonly string Id;
            public readonly int PanelMm;
            public readonly int Available;

            public Series(string id, int panelMm, int available)
            {
                Id = id;
                PanelMm = panelMm;
                Available = available;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Selected }

        public readonly struct Selection
        {
            public readonly string SeriesId;
            public readonly int Count;
            public readonly long CoveredMm;
            public readonly long ExcessMm;

            internal Selection(Series series, int count, int laneMm)
            {
                SeriesId = series.Id;
                Count = count;
                CoveredMm = (long)count * series.PanelMm;
                ExcessMm = CoveredMm - laneMm;
            }
        }

        // A blocked delivery has no operation outcome. Only Selected carries a lot.
        public static (CargoFit.Verdict Fit, Outcome? Status, Selection? Lot) Select(
            int laneMm, IReadOnlyList<Series> stock, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);
            if (laneMm <= 0 || stock == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Selection? best = null;
            foreach (var series in stock)
            {
                if (string.IsNullOrWhiteSpace(series.Id) || !ids.Add(series.Id) ||
                    series.PanelMm <= 0 || series.Available < 0)
                    return (fit, Outcome.InvalidData, null);

                // Ceiling division without adding panel length to a potentially maximal lane.
                int count = 1 + (laneMm - 1) / series.PanelMm;
                if (count > series.Available)
                    continue;

                var candidate = new Selection(series, count, laneMm);
                if (!best.HasValue || candidate.ExcessMm < best.Value.ExcessMm ||
                    (candidate.ExcessMm == best.Value.ExcessMm &&
                     string.CompareOrdinal(candidate.SeriesId, best.Value.SeriesId) < 0))
                    best = candidate;
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }
    }
}
