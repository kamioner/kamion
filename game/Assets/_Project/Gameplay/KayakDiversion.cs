using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakDiversion
    {
        // Continuous simulation minutes, [Start, End).
        public readonly struct Window
        {
            public readonly long Start, End;

            public Window(long start, long end)
            {
                Start = start;
                End = end;
            }

            internal bool Valid => Start >= 0 && End > Start;
        }

        public readonly struct Landing
        {
            public readonly string Id;
            public readonly long RouteMeters;
            public readonly Window Group, Vehicle, Open;

            public Landing(string id, long routeMeters, Window group, Window vehicle, Window open)
            {
                Id = id;
                RouteMeters = routeMeters;
                Group = group;
                Vehicle = vehicle;
                Open = open;
            }
        }

        public readonly struct Pickup
        {
            public readonly string LandingId;
            public readonly long StartMinute;

            internal Pickup(string landingId, long startMinute)
            {
                LandingId = landingId;
                StartMinute = startMinute;
            }
        }

        // Route meters increase downstream. Invalid scenarios throw after the cargo gate.
        public static (CargoFit.Verdict Verdict, Pickup? Plan) Find(
            CargoFit.Feature? declared, long reportMeters, long loadingMinutes,
            IReadOnlyList<Landing> landings)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (reportMeters < 0) throw new ArgumentOutOfRangeException(nameof(reportMeters));
            if (loadingMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(loadingMinutes));
            if (landings == null) throw new ArgumentNullException(nameof(landings));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Pickup? best = null;
            foreach (var point in landings)
            {
                if (string.IsNullOrWhiteSpace(point.Id) || !ids.Add(point.Id))
                    throw new ArgumentException("Landing IDs must be nonblank and unique.", nameof(landings));
                if (point.RouteMeters < 0 || !point.Group.Valid || !point.Vehicle.Valid || !point.Open.Valid)
                    throw new ArgumentException("Invalid route distance or window for " + point.Id, nameof(landings));

                if (point.RouteMeters <= reportMeters) continue;

                long start = Math.Max(point.Group.Start, Math.Max(point.Vehicle.Start, point.Open.Start));
                long end = Math.Min(point.Group.End, Math.Min(point.Vehicle.End, point.Open.End));
                // Both endpoints are nonnegative. Subtraction avoids overflowing start + duration.
                if (end - start < loadingMinutes) continue;

                if (!best.HasValue || start < best.Value.StartMinute ||
                    (start == best.Value.StartMinute && string.CompareOrdinal(point.Id, best.Value.LandingId) < 0))
                    best = new Pickup(point.Id, start);
            }
            return (verdict, best);
        }
    }
}
