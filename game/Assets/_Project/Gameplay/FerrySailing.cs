using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerrySailing
    {
        public enum Status { Unknown, Incompatible, Invalid, NoConnection, Found }

        // Absolute simulation minutes. The closing minute itself still qualifies.
        public readonly struct Sailing
        {
            public readonly string Id;
            public readonly string RouteId;
            public readonly bool? Active;
            public readonly long? CheckInClose;
            public readonly long? Departure;

            public Sailing(string id, string routeId, bool? active, long? checkInClose, long? departure)
            {
                Id = id;
                RouteId = routeId;
                Active = active;
                CheckInClose = checkInClose;
                Departure = departure;
            }
        }

        public static (Status State, Sailing? Selected) Select(
            CargoFit.Feature? required, CargoFit.Feature? declared,
            string routeId, long? arrival, IReadOnlyList<Sailing> schedule)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null);

            if (routeId == null || !arrival.HasValue || schedule == null)
                return (Status.Unknown, null);
            if (string.IsNullOrWhiteSpace(routeId) || arrival < 0)
                return (Status.Invalid, null);

            Sailing? best = null;
            bool incomplete = false;
            for (int i = 0; i < schedule.Count; i++)
            {
                Sailing s = schedule[i];
                if (s.Active == false) continue;
                if (s.RouteId == null)
                {
                    incomplete = true;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(s.RouteId)) return (Status.Invalid, null);
                if (s.RouteId != routeId) continue;

                if (s.CheckInClose < 0 || s.Departure < 0 || s.CheckInClose > s.Departure ||
                    (s.Id != null && string.IsNullOrWhiteSpace(s.Id)))
                    return (Status.Invalid, null);
                if (!s.Active.HasValue || s.Id == null || !s.CheckInClose.HasValue || !s.Departure.HasValue)
                {
                    incomplete = true;
                    continue;
                }

                // Compare directly so even long.MaxValue needs no exclusive-end conversion.
                if (s.CheckInClose < arrival) continue;
                if (!best.HasValue || s.Departure < best.Value.Departure ||
                    (s.Departure == best.Value.Departure && string.CompareOrdinal(s.Id, best.Value.Id) < 0))
                    best = s;
            }

            if (incomplete) return (Status.Unknown, null);
            return best.HasValue ? (Status.Found, best) : (Status.NoConnection, null);
        }
    }
}
