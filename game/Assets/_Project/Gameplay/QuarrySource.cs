using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarrySource
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        public readonly struct Source
        {
            public readonly string Id;
            public readonly string Fraction;
            public readonly int StockKg;
            public readonly int ApproachMeters;
            public readonly int DeliveryMeters;

            public Source(string id, string fraction, int stockKg, int approachMeters, int deliveryMeters)
            {
                Id = id;
                Fraction = fraction;
                StockKg = stockKg;
                ApproachMeters = approachMeters;
                DeliveryMeters = deliveryMeters;
            }
        }

        // Each ID represents one source. Only Selected carries a route.
        public static (Status Outcome, string SourceId, long? TotalMeters) Select(
            CargoFit.Feature? declared, string fraction, int loadKg, IReadOnlyList<Source> sources)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    null, null);

            if (string.IsNullOrWhiteSpace(fraction) || loadKg <= 0 || sources == null)
                return (Status.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestMeters = long.MaxValue;
            foreach (var source in sources)
            {
                if (string.IsNullOrWhiteSpace(source.Id) || !ids.Add(source.Id) ||
                    string.IsNullOrWhiteSpace(source.Fraction) || source.StockKg < 0 ||
                    source.ApproachMeters < 0 || source.DeliveryMeters < 0)
                    return (Status.InvalidInput, null, null);

                if (source.Fraction != fraction || source.StockKg < loadKg)
                    continue;

                long meters = (long)source.ApproachMeters + source.DeliveryMeters;
                if (meters < bestMeters ||
                    (meters == bestMeters && string.CompareOrdinal(source.Id, bestId) < 0))
                {
                    bestId = source.Id;
                    bestMeters = meters;
                }
            }

            if (bestId == null)
                return (Status.NoSolution, null, null);
            return (Status.Selected, bestId, bestMeters);
        }
    }
}
