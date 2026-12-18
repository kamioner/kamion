using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressPulp
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Selected }

        public readonly struct Offer
        {
            public readonly string Id;
            public readonly int Minimum, Maximum;
            public readonly long UnitGrosz, DetourGrosz;

            public Offer(string id, int minimum, int maximum, long unitGrosz, long detourGrosz)
            {
                Id = id;
                Minimum = minimum;
                Maximum = maximum;
                UnitGrosz = unitGrosz;
                DetourGrosz = detourGrosz;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string OfferId;
            public readonly int Containers;
            public readonly long NetGrosz;

            internal Result(Status state, string offerId = null, int containers = 0, long netGrosz = 0)
            {
                State = state;
                OfferId = offerId;
                Containers = containers;
                NetGrosz = netGrosz;
            }
        }

        // One sealed container occupies one pallet slot. Each offer is a separate return trip.
        public static Result Choose(CargoFit.Feature? declared, int stock, int freeSlots,
            IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (stock < 0 || freeSlots < 0 || offers == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoSolution);
            int available = Math.Min(stock, freeSlots);
            foreach (var offer in offers)
            {
                if (string.IsNullOrWhiteSpace(offer.Id) || !ids.Add(offer.Id) ||
                    offer.Minimum < 1 || offer.Maximum < offer.Minimum ||
                    offer.UnitGrosz < 0 || offer.DetourGrosz < 0)
                    return new Result(Status.InvalidData);

                // With a nonnegative rate and a fixed detour, taking more never lowers net.
                int count = Math.Min(available, offer.Maximum);
                if (count < offer.Minimum) continue;
                if (offer.UnitGrosz > long.MaxValue / count)
                    return new Result(Status.InvalidData);

                long net = count * offer.UnitGrosz - offer.DetourGrosz;
                if (net > best.NetGrosz ||
                    (net > 0 && net == best.NetGrosz && string.CompareOrdinal(offer.Id, best.OfferId) < 0))
                    best = new Result(Status.Selected, offer.Id, count, net);
            }
            return best;
        }
    }
}
