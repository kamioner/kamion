using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryShortage
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Success }

        // All stocks are measured at the same departure minute of the simulation.
        public readonly struct Site
        {
            public readonly string Id;
            public readonly int StockKg;
            public readonly int ConsumptionKgPerMinute;
            public readonly int TravelMinutes;

            public Site(string id, int stockKg, int consumptionKgPerMinute, int travelMinutes)
            {
                Id = id;
                StockKg = stockKg;
                ConsumptionKgPerMinute = consumptionKgPerMinute;
                TravelMinutes = travelMinutes;
            }
        }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly string SiteId;
            // Signed minutes, unreduced. Only Success has a positive denominator.
            public readonly long Numerator;
            public readonly int Denominator;

            internal Result(Status outcome, string siteId = null, long numerator = 0, int denominator = 0)
            {
                Outcome = outcome;
                SiteId = siteId;
                Numerator = numerator;
                Denominator = denominator;
            }
        }

        public static Result Select(CargoFit.Feature? declared, IReadOnlyList<Site> sites)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);
            if (sites == null)
                return new Result(Status.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoSolution);
            foreach (var site in sites)
            {
                int rate = site.ConsumptionKgPerMinute;
                if (string.IsNullOrWhiteSpace(site.Id) || !ids.Add(site.Id) ||
                    site.StockKg < 0 || rate < 0 || site.TravelMinutes < 0)
                    return new Result(Status.InvalidInput);
                if (rate == 0) continue;

                // Int32 inputs bound the numerator below 2^62 in magnitude.
                // Cross products fit exactly in the 96-bit decimal significand (< 2^93).
                long remaining = checked(site.StockKg - (long)site.TravelMinutes * rate);
                if (best.Outcome == Status.Success)
                {
                    int order = decimal.Compare((decimal)remaining * best.Denominator,
                                                (decimal)best.Numerator * rate);
                    if (order > 0 || (order == 0 && string.CompareOrdinal(site.Id, best.SiteId) > 0))
                        continue;
                }

                best = new Result(Status.Success, site.Id, remaining, rate);
            }
            return best;
        }
    }
}
