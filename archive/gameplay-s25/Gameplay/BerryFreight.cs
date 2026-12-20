using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryFreight
    {
        public readonly struct Settlement
        {
            public readonly long TotalGrosze;
            public readonly long DifferenceGrosze;

            internal Settlement(long total, long offer)
            {
                TotalGrosze = total;
                DifferenceGrosze = total - offer;
            }
        }

        // One batch. Invalid data throws ArgumentException, unrepresentable totals
        // throw OverflowException. Only a compatible vehicle gets a settlement.
        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing,
            Settlement? Payment) Calculate(CargoFit.Feature? declared, string batchId,
            long offerGrosze, long rejectedGrams,
            IReadOnlyList<(string ClassId, long Grams)> accepted,
            IReadOnlyList<(string ClassId, long GroszePerKg)> rates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, fit.Missing, null);

            ValidateId(batchId);
            if (offerGrosze < 0) throw new ArgumentOutOfRangeException(nameof(offerGrosze));
            if (rejectedGrams < 0) throw new ArgumentOutOfRangeException(nameof(rejectedGrams));
            if (accepted == null) throw new ArgumentNullException(nameof(accepted));
            if (rates == null) throw new ArgumentNullException(nameof(rates));

            var prices = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var rate in rates)
            {
                ValidateId(rate.ClassId);
                if (rate.GroszePerKg < 0) throw new ArgumentOutOfRangeException(nameof(rates));
                prices.Add(rate.ClassId, rate.GroszePerKg);
            }

            long batchGrams = rejectedGrams;
            decimal milliGrosze = 0;
            foreach (var item in accepted)
            {
                ValidateId(item.ClassId);
                if (item.Grams <= 0) throw new ArgumentOutOfRangeException(nameof(accepted));
                if (!prices.TryGetValue(item.ClassId, out long price))
                    throw new ArgumentException("Missing rate for " + item.ClassId, nameof(rates));

                batchGrams = checked(batchGrams + item.Grams);
                milliGrosze += (decimal)item.Grams * price;
            }
            if (batchGrams == 0) throw new ArgumentException("Empty batch.", nameof(accepted));

            // Integer products stay exact even when the intermediate exceeds Int64.
            long total = (long)decimal.Round(milliGrosze / 1000m, 0, MidpointRounding.AwayFromZero);
            return (fit.Status, fit.Missing, new Settlement(total, offerGrosze));
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Invalid batch or class ID.", nameof(id));
            foreach (char c in id)
                if (char.IsControl(c)) throw new ArgumentException("Control character in ID.", nameof(id));
        }
    }
}
