using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourHandoff
    {
        public enum Outcome { InvalidData, Infeasible, Planned }

        // Null timetable means unrestricted departure. An empty timetable has no service.
        public readonly struct Leg
        {
            public readonly string Id;
            public readonly long TravelMinutes;
            public readonly IReadOnlyList<(string Id, long Minute)> Timetable;

            public Leg(string id, long travelMinutes,
                IReadOnlyList<(string Id, long Minute)> timetable = null)
            {
                Id = id;
                TravelMinutes = travelMinutes;
                Timetable = timetable;
            }
        }

        // All times are absolute simulation minutes from zero. Arrival at the deadline is valid.
        public static (CargoFit.Verdict Verdict, Outcome? Status, long? LatestStart,
            IReadOnlyList<(string LegId, string ServiceId, long Departure)> Departures)
            Plan(CargoFit.Feature? declared, long openingMinute, long dismantlingMinutes,
                long packingMinutes, long assemblyMinutes, IReadOnlyList<Leg> legs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null, null);

            if (openingMinute < 0 || dismantlingMinutes < 0 || packingMinutes < 0 ||
                assemblyMinutes < 0 || !ValidRoute(legs))
                return (verdict, Outcome.InvalidData, null, null);

            var departures = new (string LegId, string ServiceId, long Departure)[legs.Count];
            long deadline = openingMinute - assemblyMinutes;
            for (int i = legs.Count - 1; i >= 0; --i)
            {
                Leg leg = legs[i];
                if (deadline < leg.TravelMinutes)
                    return (verdict, Outcome.Infeasible, null, null);

                deadline -= leg.TravelMinutes;
                string service = null;
                if (leg.Timetable != null)
                {
                    long best = -1;
                    foreach (var trip in leg.Timetable)
                    {
                        if (trip.Minute <= deadline && (trip.Minute > best ||
                            (trip.Minute == best && string.CompareOrdinal(trip.Id, service) < 0)))
                        {
                            best = trip.Minute;
                            service = trip.Id;
                        }
                    }
                    if (best < 0)
                        return (verdict, Outcome.Infeasible, null, null);
                    deadline = best;
                }
                departures[i] = (leg.Id, service, deadline);
            }

            // Compare before subtracting so even maximum durations cannot wrap.
            if (deadline < packingMinutes || deadline - packingMinutes < dismantlingMinutes)
                return (verdict, Outcome.Infeasible, null, null);

            return (verdict, Outcome.Planned, deadline - packingMinutes - dismantlingMinutes,
                Array.AsReadOnly(departures));
        }

        private static bool ValidRoute(IReadOnlyList<Leg> legs)
        {
            if (legs == null || legs.Count == 0) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var leg in legs)
            {
                if (string.IsNullOrWhiteSpace(leg.Id) || !ids.Add(leg.Id) ||
                    leg.TravelMinutes <= 0) return false;
                if (leg.Timetable == null) continue;

                var services = new HashSet<string>(StringComparer.Ordinal);
                foreach (var trip in leg.Timetable)
                    if (string.IsNullOrWhiteSpace(trip.Id) || !services.Add(trip.Id) ||
                        trip.Minute < 0 || trip.Minute > long.MaxValue - leg.TravelMinutes)
                        return false;
            }
            return true;
        }
    }
}
