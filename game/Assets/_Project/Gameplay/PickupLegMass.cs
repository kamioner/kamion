using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupLegMass
    {
        public enum Status { Unknown, Incompatible, MissingData, Invalid, Overflow, WithinLimit, Exceeded }

        public readonly struct Leg
        {
            public readonly string Id;
            public readonly long? DepartureMinute;
            public readonly long? PickupGrossKg;
            public readonly long? LimitKg;

            public Leg(string id, long? departureMinute, long? pickupGrossKg, long? limitKg)
            {
                Id = id;
                DepartureMinute = departureMinute;
                PickupGrossKg = pickupGrossKg;
                LimitKg = limitKg;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string LegId;
            public readonly long? ExcessKg;

            internal Result(Status state, string legId = null, long? excessKg = null)
            {
                State = state;
                LegId = legId;
                ExcessKg = excessKg;
            }
        }

        // Departure minutes share one simulation epoch. Zero pickup keeps the previous mass.
        public static Result Check(CargoFit.Feature? declared, long? initialKg, IReadOnlyList<Leg> legs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (!initialKg.HasValue || legs == null || legs.Count == 0)
                return new Result(Status.MissingData);
            if (initialKg < 0) return new Result(Status.Invalid);

            var ordered = new Leg[legs.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Length; i++)
            {
                Leg leg = legs[i];
                if (leg.Id == null || !leg.DepartureMinute.HasValue ||
                    !leg.PickupGrossKg.HasValue || !leg.LimitKg.HasValue)
                    return new Result(Status.MissingData);
                if (string.IsNullOrWhiteSpace(leg.Id) || !ids.Add(leg.Id) ||
                    leg.DepartureMinute < 0 || leg.PickupGrossKg < 0 || leg.LimitKg < 0)
                    return new Result(Status.Invalid);
                ordered[i] = leg;
            }

            Array.Sort(ordered, (a, b) =>
            {
                int time = a.DepartureMinute.Value.CompareTo(b.DepartureMinute.Value);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            long mass = initialKg.Value;
            foreach (Leg leg in ordered)
            {
                long pickup = leg.PickupGrossKg.Value;
                if (pickup > long.MaxValue - mass) return new Result(Status.Overflow, leg.Id);
                mass += pickup;
                long limit = leg.LimitKg.Value;
                if (mass > limit) return new Result(Status.Exceeded, leg.Id, mass - limit);
            }
            return new Result(Status.WithinLimit, excessKg: 0);
        }
    }
}
