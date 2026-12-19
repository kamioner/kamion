using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsRush
    {
        public readonly struct Offer
        {
            public readonly string Id;
            public readonly long BonusGr, ExtraFuelMl, ExtraTollsGr, ArrivalMinute, DeadlineMinute;

            public Offer(string id, long bonusGr, long extraFuelMl, long extraTollsGr,
                long arrivalMinute, long deadlineMinute)
            {
                Id = id;
                BonusGr = bonusGr;
                ExtraFuelMl = extraFuelMl;
                ExtraTollsGr = extraTollsGr;
                ArrivalMinute = arrivalMinute;
                DeadlineMinute = deadlineMinute;
            }
        }

        public readonly struct Result
        {
            public readonly string Id;
            public readonly bool OnTime;
            public readonly long EarnedBonusGr, FuelGr, NetGr;
            public bool Recommended => OnTime && NetGr > 0;

            internal Result(Offer offer, long fuelGr)
            {
                Id = offer.Id;
                OnTime = offer.ArrivalMinute <= offer.DeadlineMinute;
                EarnedBonusGr = OnTime ? offer.BonusGr : 0;
                FuelGr = fuelGr;
                NetGr = checked(EarnedBonusGr - (fuelGr + offer.ExtraTollsGr));
            }
        }

        // Independent pallet offers in input order, one fixed price from settings.
        // Missing results mean cargo was not cleared. Invalid data throws.
        public static (CargoFit.Verdict Status, IReadOnlyList<Result> Results) Evaluate(
            CargoFit.Feature? declared, long priceGrPerLitre, IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Result>());

            if (priceGrPerLitre <= 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (offers == null) throw new ArgumentNullException(nameof(offers));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new Result[offers.Count];
            for (int i = 0; i < results.Length; i++)
            {
                Offer offer = offers[i];
                if (string.IsNullOrWhiteSpace(offer.Id) || offer.Id.Trim() != offer.Id || !ids.Add(offer.Id))
                    throw new ArgumentException($"Invalid or duplicate ID at index {i}.", nameof(offers));
                if (offer.BonusGr < 0 || offer.ExtraFuelMl < 0 || offer.ExtraTollsGr < 0 ||
                    offer.ArrivalMinute < 0 || offer.DeadlineMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(offers), $"Negative value at index {i}.");

                // Decimal keeps the product exact for every cost that fits in Int64.
                decimal cost = (decimal)offer.ExtraFuelMl * priceGrPerLitre / 1000m;
                long fuelGr = (long)decimal.Round(cost, 0, MidpointRounding.AwayFromZero);
                results[i] = new Result(offer, fuelGr);
            }
            return (fit.Status, results);
        }
    }
}
