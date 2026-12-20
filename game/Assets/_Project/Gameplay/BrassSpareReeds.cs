using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassSpareReeds
    {
        public enum Outcome { InvalidData, NoStock, TooLate, Found }

        public readonly struct Shop
        {
            public readonly string Id;
            public readonly int Reeds, ValveOils;
            public readonly long Opens, Closes, IssueMinutes;
            public readonly long OutboundMm, ReturnMm, OutboundMinutes, ReturnMinutes;

            public Shop(string id, int reeds, int valveOils, long opens, long closes,
                long issueMinutes, long outboundMm, long returnMm, long outboundMinutes, long returnMinutes)
            {
                Id = id;
                Reeds = reeds;
                ValveOils = valveOils;
                Opens = opens;
                Closes = closes;
                IssueMinutes = issueMinutes;
                OutboundMm = outboundMm;
                ReturnMm = returnMm;
                OutboundMinutes = outboundMinutes;
                ReturnMinutes = returnMinutes;
            }
        }

        public readonly struct Trip
        {
            public readonly string ShopId;
            public readonly long DistanceMm, Arrival, IssueStart, IssueEnd, ReturnAt;

            internal Trip(Shop shop, long departure)
            {
                checked
                {
                    ShopId = shop.Id;
                    DistanceMm = shop.OutboundMm + shop.ReturnMm;
                    Arrival = departure + shop.OutboundMinutes;
                    IssueStart = Math.Max(Arrival, shop.Opens);
                    IssueEnd = IssueStart + shop.IssueMinutes;
                    ReturnAt = IssueEnd + shop.ReturnMinutes;
                }
            }

            internal bool BetterThan(Trip other)
            {
                if (DistanceMm != other.DistanceMm) return DistanceMm < other.DistanceMm;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(ShopId, other.ShopId) < 0;
            }
        }

        // All times are continuous simulation minutes. One shop must fill the entire order.
        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Selection) Choose(
            CargoFit.Feature? declared, int reeds, int valveOils, long departure, long deadline,
            IReadOnlyList<Shop> shops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (shops == null || reeds <= 0 || valveOils <= 0 || departure < 0 || deadline < departure)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            bool stocked = false;
            foreach (var shop in shops)
            {
                if (string.IsNullOrWhiteSpace(shop.Id) || shop.Id.Trim() != shop.Id || !ids.Add(shop.Id) ||
                    shop.Reeds < 0 || shop.ValveOils < 0 || shop.Opens < 0 || shop.Closes <= shop.Opens ||
                    shop.IssueMinutes <= 0 || shop.OutboundMm < 0 || shop.ReturnMm < 0 ||
                    shop.OutboundMinutes < 0 || shop.ReturnMinutes < 0)
                    return (fit, Outcome.InvalidData, null);

                Trip trip;
                try { trip = new Trip(shop, departure); }
                catch (OverflowException) { return (fit, Outcome.InvalidData, null); }

                if (shop.Reeds < reeds || shop.ValveOils < valveOils) continue;
                stocked = true;
                // [IssueStart, IssueEnd) must fit inside [Opens, Closes).
                if (trip.IssueEnd > shop.Closes || trip.ReturnAt > deadline) continue;
                if (!best.HasValue || trip.BetterThan(best.Value)) best = trip;
            }

            if (best.HasValue) return (fit, Outcome.Found, best);
            return (fit, stocked ? Outcome.TooLate : Outcome.NoStock, null);
        }
    }
}
