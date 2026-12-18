using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightCircuit
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoRecommendation, Recommended }

        public readonly struct Offer
        {
            public readonly string Id;
            public readonly long TravelMinutes, ServiceMinutes, OpensAt, ClosesAt;
            public readonly long RevenueGr, EmptyTravelCostGr;

            public Offer(string id, long travelMinutes, long serviceMinutes, long opensAt,
                long closesAt, long revenueGr, long emptyTravelCostGr)
            {
                Id = id;
                TravelMinutes = travelMinutes;
                ServiceMinutes = serviceMinutes;
                OpensAt = opensAt;
                ClosesAt = closesAt;
                RevenueGr = revenueGr;
                EmptyTravelCostGr = emptyTravelCostGr;
            }
        }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly string OfferId;
            public readonly long NetGr, StartsAt, FinishesAt;

            internal Result(Status status, string offerId = null, long netGr = 0,
                long startsAt = 0, long finishesAt = 0)
            {
                Status = status;
                OfferId = offerId;
                NetGr = netGr;
                StartsAt = startsAt;
                FinishesAt = finishesAt;
            }
        }

        // All timestamps are simulation minutes. Completion must precede closing.
        public static Result Recommend(CargoFit.Feature? declared, long now, IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (now < 0 || offers == null) return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoRecommendation);
            long bestTravel = 0;
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id) ||
                    offer.OpensAt < 0 || offer.ClosesAt <= offer.OpensAt ||
                    offer.TravelMinutes < 0 || offer.ServiceMinutes < 0 ||
                    offer.RevenueGr < 0 || offer.EmptyTravelCostGr < 0 ||
                    offer.TravelMinutes > long.MaxValue - now)
                    return new Result(Status.InvalidData);

                long start = Math.Max(now + offer.TravelMinutes, offer.OpensAt);
                if (offer.ServiceMinutes > long.MaxValue - start)
                    return new Result(Status.InvalidData);

                long finish = start + offer.ServiceMinutes;
                long net = offer.RevenueGr - offer.EmptyTravelCostGr;
                if (finish >= offer.ClosesAt || net < 0) continue;

                if (best.Status == Status.NoRecommendation || net > best.NetGr ||
                    (net == best.NetGr && (offer.TravelMinutes < bestTravel ||
                     (offer.TravelMinutes == bestTravel && string.CompareOrdinal(offer.Id, best.OfferId) < 0))))
                {
                    best = new Result(Status.Recommended, offer.Id, net, start, finish);
                    bestTravel = offer.TravelMinutes;
                }
            }
            return best;
        }
    }
}
