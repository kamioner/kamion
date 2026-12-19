using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayReturnLoop
    {
        public readonly struct Variant
        {
            public readonly string Id;
            public readonly long ToPointMm, ToWarehouseMm;
            public readonly long ToPointMinutes, ToWarehouseMinutes;
            public readonly long OpenMinute, CloseMinute, ServiceMinutes;

            public Variant(string id, long toPointMm, long toWarehouseMm,
                long toPointMinutes, long toWarehouseMinutes,
                long openMinute, long closeMinute, long serviceMinutes)
            {
                Id = id;
                ToPointMm = toPointMm;
                ToWarehouseMm = toWarehouseMm;
                ToPointMinutes = toPointMinutes;
                ToWarehouseMinutes = toWarehouseMinutes;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Plan
        {
            public readonly string Id;
            public readonly long DistanceMm, ArrivalMinute, ServiceStartMinute;
            public readonly long ReturnedMinute, WarehouseMinute;
            public long WaitMinutes => ServiceStartMinute - ArrivalMinute;

            internal Plan(Variant route, long departureMinute)
            {
                Id = route.Id;
                checked
                {
                    DistanceMm = route.ToPointMm + route.ToWarehouseMm;
                    ArrivalMinute = departureMinute + route.ToPointMinutes;
                    ServiceStartMinute = Math.Max(ArrivalMinute, route.OpenMinute);
                    ReturnedMinute = ServiceStartMinute + route.ServiceMinutes;
                    WarehouseMinute = ReturnedMinute + route.ToWarehouseMinutes;
                }
            }
        }

        // Compatible + null means no feasible route. Invalid definitions and
        // unrepresentable totals raise ArgumentException and OverflowException respectively.
        // The deadline applies to handover at the point, before the final leg.
        public static (CargoFit.Verdict Status, Plan? Result) Select(CargoFit.Feature? declared,
            long departureMinute, long deadlineMinute, IReadOnlyList<Variant> variants)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (departureMinute < 0) throw new ArgumentOutOfRangeException(nameof(departureMinute));
            if (deadlineMinute < 0) throw new ArgumentOutOfRangeException(nameof(deadlineMinute));
            if (variants == null) throw new ArgumentNullException(nameof(variants));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var route in variants)
            {
                if (string.IsNullOrWhiteSpace(route.Id) || route.Id.Trim() != route.Id || !ids.Add(route.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed IDs.", nameof(variants));
                if (route.ToPointMm < 0 || route.ToWarehouseMm < 0 ||
                    route.ToPointMinutes < 0 || route.ToWarehouseMinutes < 0 ||
                    route.OpenMinute < 0 || route.CloseMinute <= route.OpenMinute || route.ServiceMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(variants), route.Id);

                var plan = new Plan(route, departureMinute);
                if (plan.ServiceStartMinute >= route.CloseMinute ||
                    plan.ReturnedMinute > route.CloseMinute || plan.ReturnedMinute > deadlineMinute)
                    continue;

                if (!best.HasValue || plan.DistanceMm < best.Value.DistanceMm ||
                    (plan.DistanceMm == best.Value.DistanceMm && string.CompareOrdinal(plan.Id, best.Value.Id) < 0))
                    best = plan;
            }
            return (fit.Status, best);
        }
    }
}
