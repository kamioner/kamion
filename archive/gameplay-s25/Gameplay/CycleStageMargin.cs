using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageMargin
    {
        public readonly struct Breakdown
        {
            public readonly long BaseGr, BonusesGr, RevenueGr, FeesGr, FuelMl, FuelGr, MarginGr;

            internal Breakdown(long baseGr, long bonusesGr, long feesGr, long fuelMl, long fuelGr)
            {
                BaseGr = baseGr;
                BonusesGr = bonusesGr;
                RevenueGr = checked(baseGr + bonusesGr);
                FeesGr = feesGr;
                FuelMl = fuelMl;
                FuelGr = fuelGr;
                MarginGr = checked(RevenueGr - feesGr - fuelGr);
            }
        }

        // A missing breakdown means the vehicle was not cleared for pallets.
        // Invalid scenario data and unrepresentable totals throw separately.
        public static (CargoFit.Verdict Status, Breakdown? Plan) Calculate(
            CargoFit.Feature? declared, long baseGr,
            IReadOnlyList<(string Id, long BonusGr)> prices,
            IReadOnlyList<string> confirmations, IReadOnlyList<long> feesGr,
            IReadOnlyList<long> legsMl, long priceGrPerLitre)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (baseGr < 0) throw new ArgumentOutOfRangeException(nameof(baseGr));
            if (priceGrPerLitre < 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (prices == null) throw new ArgumentNullException(nameof(prices));
            if (confirmations == null) throw new ArgumentNullException(nameof(confirmations));

            var rates = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var point in prices)
            {
                if (string.IsNullOrWhiteSpace(point.Id))
                    throw new ArgumentException("Missing point ID.", nameof(prices));
                if (point.BonusGr < 0) throw new ArgumentOutOfRangeException(nameof(prices));
                rates.Add(point.Id, point.BonusGr);
            }

            var paid = new HashSet<string>(StringComparer.Ordinal);
            long bonuses = 0;
            foreach (string id in confirmations)
            {
                if (id == null || !rates.TryGetValue(id, out long rate))
                    throw new ArgumentException("Unknown point ID.", nameof(confirmations));
                if (paid.Add(id)) bonuses = checked(bonuses + rate);
            }

            long fees = Sum(feesGr, nameof(feesGr));
            long ml = Sum(legsMl, nameof(legsMl));
            // Decimal holds the exact product whenever the rounded cost fits in Int64.
            long fuel = (long)decimal.Round((decimal)ml * priceGrPerLitre / 1000m,
                0, MidpointRounding.AwayFromZero);
            return (fit.Status, new Breakdown(baseGr, bonuses, fees, ml, fuel));
        }

        private static long Sum(IReadOnlyList<long> entries, string parameter)
        {
            if (entries == null) throw new ArgumentNullException(parameter);
            long total = 0;
            foreach (long value in entries)
            {
                if (value < 0) throw new ArgumentOutOfRangeException(parameter);
                total = checked(total + value);
            }
            return total;
        }
    }
}
