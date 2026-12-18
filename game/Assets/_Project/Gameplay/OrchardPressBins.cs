using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressBins
    {
        public enum Status { Unknown, Incompatible, InvalidData, Ready, Shortage }

        public readonly struct Orchard
        {
            public readonly string Id;
            public readonly int ForecastKg;
            public readonly int EmptyBins;

            public Orchard(string id, int forecastKg, int emptyBins)
            {
                Id = id;
                ForecastKg = forecastKg;
                EmptyBins = emptyBins;
            }
        }

        public readonly struct Need
        {
            public readonly string Id;
            public readonly int AdditionalBins;

            internal Need(string id, int additionalBins)
            {
                Id = id;
                AdditionalBins = additionalBins;
            }
        }

        public static (Status State, IReadOnlyList<Need> Needs, int TotalBins, int MissingBins)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Orchard> orchards,
                int kgPerBin, int warehouseBins)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    Array.Empty<Need>(), 0, 0);

            var invalid = (Status.InvalidData, (IReadOnlyList<Need>)Array.Empty<Need>(), 0, 0);
            if (orchards == null || kgPerBin <= 0 || warehouseBins < 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var needs = new List<Need>();
            int total = 0;
            foreach (var orchard in orchards)
            {
                if (string.IsNullOrWhiteSpace(orchard.Id) || !ids.Add(orchard.Id) ||
                    orchard.ForecastKg < 0 || orchard.EmptyBins < 0)
                    return invalid;

                long remaining = orchard.ForecastKg - (long)orchard.EmptyBins * kgPerBin;
                int bins = remaining <= 0 ? 0 : (int)(1 + (remaining - 1) / kgPerBin);
                if (bins > int.MaxValue - total)
                    return invalid;
                total += bins;
                needs.Add(new Need(orchard.Id, bins));
            }

            needs.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            int missing = Math.Max(0, total - warehouseBins);
            return (missing == 0 ? Status.Ready : Status.Shortage, needs.AsReadOnly(), total, missing);
        }
    }
}
