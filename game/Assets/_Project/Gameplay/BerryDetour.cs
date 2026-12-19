using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryDetour
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long OpenMinute, CloseMinute, ServiceMinutes;

            public Stop(string id, long openMinute, long closeMinute, long serviceMinutes)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                ServiceMinutes = serviceMinutes;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Id == Id.Trim() &&
                OpenMinute >= 0 && CloseMinute > OpenMinute && ServiceMinutes >= 0;

            internal bool Serve(ref long minute)
            {
                long start = Math.Max(minute, OpenMinute);
                if (start >= CloseMinute || ServiceMinutes > CloseMinute - start)
                    return false;
                minute = start + ServiceMinutes;
                return true;
            }
        }

        // From the previous destination (initially the departure point) to Destination.
        // Inserting the pickup replaces DirectMinutes with the two directed legs.
        public readonly struct Leg
        {
            public readonly Stop Destination;
            public readonly long DirectMinutes, ToPickupMinutes, FromPickupMinutes;

            public Leg(Stop destination, long directMinutes, long toPickupMinutes, long fromPickupMinutes)
            {
                Destination = destination;
                DirectMinutes = directMinutes;
                ToPickupMinutes = toPickupMinutes;
                FromPickupMinutes = fromPickupMinutes;
            }
        }

        public enum Status { EquipmentBlocked, InvalidData, Infeasible, Feasible }

        public readonly struct Schedule
        {
            public readonly int BeforeLegIndex;
            public readonly long PlannedFinishMinute, FinishMinute;
            public long DeltaMinutes => FinishMinute - PlannedFinishMinute;

            internal Schedule(int index, long plan, long finish)
            {
                BeforeLegIndex = index;
                PlannedFinishMinute = plan;
                FinishMinute = finish;
            }
        }

        // Absolute simulation minutes, no midnight reset. Last destination is the sorting plant.
        // The baseline must be feasible for a meaningful comparison.
        public static (Status Outcome, CargoFit.Verdict Fit, IReadOnlyList<CargoFit.Feature> Missing,
            Schedule? Best) Evaluate(CargoFit.Feature? declared, long departureMinute,
                IReadOnlyList<Leg> route, Stop pickup)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.EquipmentBlocked, fit.Status, fit.Missing, null);

            var invalid = (Status.InvalidData, fit.Status, fit.Missing, (Schedule?)null);
            if (departureMinute < 0 || route == null || route.Count == 0 || !pickup.Valid)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal) { pickup.Id };
            foreach (var leg in route)
                if (!leg.Destination.Valid || !ids.Add(leg.Destination.Id) ||
                    leg.DirectMinutes < 0 || leg.ToPickupMinutes < 0 || leg.FromPickupMinutes < 0)
                    return invalid;

            try
            {
                if (!TryFinish(route, departureMinute, pickup, -1, out long plan))
                    return (Status.Infeasible, fit.Status, fit.Missing, null);

                Schedule? best = null;
                for (int i = 0; i < route.Count; i++)
                    if (TryFinish(route, departureMinute, pickup, i, out long finish) &&
                        (!best.HasValue || finish < best.Value.FinishMinute))
                        best = new Schedule(i, plan, finish);

                return (best.HasValue ? Status.Feasible : Status.Infeasible, fit.Status, fit.Missing, best);
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }

        private static bool TryFinish(IReadOnlyList<Leg> route, long departure, Stop pickup,
            int beforeLeg, out long minute)
        {
            minute = departure;
            checked
            {
                for (int i = 0; i < route.Count; i++)
                {
                    Leg leg = route[i];
                    if (i == beforeLeg)
                    {
                        minute += leg.ToPickupMinutes;
                        if (!pickup.Serve(ref minute)) return false;
                        minute += leg.FromPickupMinutes;
                    }
                    else
                        minute += leg.DirectMinutes;

                    if (!leg.Destination.Serve(ref minute)) return false;
                }
            }
            return true;
        }
    }
}
