using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeDetour
    {
        public readonly struct Variant
        {
            public readonly string Id;
            public readonly long ExtraMm, ToSchoolMinutes, ToBaseMinutes;

            public Variant(string id, long extraMm, long toSchoolMinutes, long toBaseMinutes)
            {
                Id = id;
                ExtraMm = extraMm;
                ToSchoolMinutes = toSchoolMinutes;
                ToBaseMinutes = toBaseMinutes;
            }
        }

        public readonly struct Plan
        {
            public readonly Variant Route;
            public readonly long ArrivalMinute, PickupMinute, FinishedMinute, ReturnMinute;
            public long WaitMinutes => PickupMinute - ArrivalMinute;

            internal Plan(Variant route, long arrival, long pickup, long finished, long back)
            {
                Route = route;
                ArrivalMinute = arrival;
                PickupMinute = pickup;
                FinishedMinute = finished;
                ReturnMinute = back;
            }
        }

        // Compatible + null means no feasible route. Invalid data throws ArgumentException.
        public static (CargoFit.Verdict Status, Plan? Choice) Choose(
            CargoFit.Feature? declared, IReadOnlyList<Variant> variants, long departureMinute,
            long openMinute, long closeMinute, long serviceMinutes, long deadlineMinute)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (variants == null) throw new ArgumentNullException(nameof(variants));
            if (departureMinute < 0 || openMinute < 0 || closeMinute <= openMinute ||
                serviceMinutes < 0 || deadlineMinute < 0)
                throw new ArgumentException("Invalid pickup schedule.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var route in variants)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || route.Id != route.Id.Trim() ||
                    !ids.Add(route.Id) || route.ExtraMm < 0 ||
                    route.ToSchoolMinutes < 0 || route.ToBaseMinutes < 0)
                    throw new ArgumentException("Invalid or duplicate variant.", nameof(variants));

                Plan candidate;
                try
                {
                    checked
                    {
                        long arrival = departureMinute + route.ToSchoolMinutes;
                        long pickup = Math.Max(arrival, openMinute);
                        long finished = pickup + serviceMinutes;
                        candidate = new Plan(route, arrival, pickup, finished, finished + route.ToBaseMinutes);
                    }
                }
                catch (OverflowException ex)
                {
                    throw new ArgumentException("Schedule exceeds simulation range.", nameof(variants), ex);
                }

                if (candidate.PickupMinute >= closeMinute || candidate.FinishedMinute > closeMinute ||
                    candidate.ReturnMinute > deadlineMinute) continue;
                if (!best.HasValue || Better(candidate, best.Value)) best = candidate;
            }
            return (verdict, best);
        }

        private static bool Better(Plan candidate, Plan current)
        {
            if (candidate.Route.ExtraMm != current.Route.ExtraMm)
                return candidate.Route.ExtraMm < current.Route.ExtraMm;
            if (candidate.ReturnMinute != current.ReturnMinute)
                return candidate.ReturnMinute < current.ReturnMinute;
            return string.CompareOrdinal(candidate.Route.Id, current.Route.Id) < 0;
        }
    }
}
