using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerHandoff
    {
        public enum Outcome { InvalidData, Infeasible, Scheduled }

        // Availability at the site, in simulation minutes. Travel only breaks ties.
        public readonly struct Place
        {
            public readonly string Id;
            public readonly long DriverFrom, DriverTo, CrewFrom, CrewTo, TravelMinutes;

            public Place(string id, long driverFrom, long driverTo, long crewFrom, long crewTo,
                long travelMinutes)
            {
                Id = id;
                DriverFrom = driverFrom;
                DriverTo = driverTo;
                CrewFrom = crewFrom;
                CrewTo = crewTo;
                TravelMinutes = travelMinutes;
            }
        }

        public readonly struct Handoff
        {
            public readonly string PlaceId;
            public readonly long From, To;

            internal Handoff(string id, long from, long to)
            {
                PlaceId = id;
                From = from;
                To = to;
            }
        }

        public static (CargoFit.Verdict Cargo, Outcome? Status, Handoff? Meeting) Choose(
            CargoFit.Feature? declared, IReadOnlyList<Place> places, long serviceMinutes)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, null, null);
            if (places == null || serviceMinutes <= 0)
                return (cargo, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Handoff? best = null;
            long bestTravel = 0;
            foreach (var place in places)
            {
                if (string.IsNullOrWhiteSpace(place.Id) || place.Id != place.Id.Trim() ||
                    !ids.Add(place.Id) || place.TravelMinutes < 0 ||
                    place.DriverFrom < 0 || place.DriverTo <= place.DriverFrom ||
                    place.CrewFrom < 0 || place.CrewTo <= place.CrewFrom)
                    return (cargo, Outcome.InvalidData, null);

                long start = Math.Max(place.DriverFrom, place.CrewFrom);
                long limit = Math.Min(place.DriverTo, place.CrewTo);
                // Check capacity before adding, even at the last representable minute.
                if (limit - start < serviceMinutes) continue;

                long end = checked(start + serviceMinutes);
                if (!best.HasValue || end < best.Value.To ||
                    (end == best.Value.To && (place.TravelMinutes < bestTravel ||
                     (place.TravelMinutes == bestTravel &&
                      string.CompareOrdinal(place.Id, best.Value.PlaceId) < 0))))
                {
                    best = new Handoff(place.Id, start, end);
                    bestTravel = place.TravelMinutes;
                }
            }

            return best.HasValue
                ? (cargo, Outcome.Scheduled, best)
                : (cargo, Outcome.Infeasible, null);
        }
    }
}
