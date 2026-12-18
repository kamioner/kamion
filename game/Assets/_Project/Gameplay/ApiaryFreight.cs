using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryFreight
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoOffer, Selected }

        public readonly struct Offer
        {
            public readonly string Id;
            public readonly long MinGrams, MaxGrams, GuaranteeGr, RateGrPerKg, ApproachCostGr;

            public Offer(string id, long minGrams, long maxGrams, long guaranteeGr,
                long rateGrPerKg, long approachCostGr)
            {
                Id = id;
                MinGrams = minGrams;
                MaxGrams = maxGrams;
                GuaranteeGr = guaranteeGr;
                RateGrPerKg = rateGrPerKg;
                ApproachCostGr = approachCostGr;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string OfferId;
            public readonly long NetGr;

            internal Result(Status state, string offerId = null, long netGr = 0)
            {
                State = state;
                OfferId = offerId;
                NetGr = netGr;
            }
        }

        // Gr denotes grosze. Only Selected carries a quote, including a possible zero net.
        public static Result Select(CargoFit.Feature? declared, long acceptedGrams, IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown);

            if (acceptedGrams < 0 || offers == null)
                return new Result(Status.InvalidData);

            long kg = acceptedGrams / 1000 + (acceptedGrams % 1000 == 0 ? 0 : 1);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoOffer);
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id) ||
                    offer.MinGrams < 0 || offer.MaxGrams < offer.MinGrams ||
                    offer.GuaranteeGr < 0 || offer.RateGrPerKg < 0 || offer.ApproachCostGr < 0)
                    return new Result(Status.InvalidData);

                if (acceptedGrams < offer.MinGrams || acceptedGrams > offer.MaxGrams)
                    continue;

                if (kg > 0 && offer.RateGrPerKg > long.MaxValue / kg)
                    return new Result(Status.InvalidData);

                long net = Math.Max(offer.GuaranteeGr, kg * offer.RateGrPerKg) - offer.ApproachCostGr;
                if (net >= 0 && (best.State == Status.NoOffer || net > best.NetGr ||
                    (net == best.NetGr && string.CompareOrdinal(offer.Id, best.OfferId) < 0)))
                    best = new Result(Status.Selected, offer.Id, net);
            }
            return best;
        }
    }
}
