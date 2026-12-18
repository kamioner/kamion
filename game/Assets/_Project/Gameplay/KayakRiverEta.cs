using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakRiverEta
    {
        // Travel times describe the incoming leg. The first point has no incoming leg.
        public readonly struct Point
        {
            public readonly string Id;
            public readonly long MinTravelMinutes;
            public readonly long MaxTravelMinutes;
            public readonly long StopMinutes;

            public Point(string id, long minTravelMinutes, long maxTravelMinutes, long stopMinutes)
            {
                Id = id;
                MinTravelMinutes = minTravelMinutes;
                MaxTravelMinutes = maxTravelMinutes;
                StopMinutes = stopMinutes;
            }
        }

        public readonly struct Arrival
        {
            public readonly long EarliestMinute;
            public readonly long LatestMinute;

            internal Arrival(long earliest, long latest)
            {
                EarliestMinute = earliest;
                LatestMinute = latest;
            }
        }

        // Report time includes the completed stop. Arrival precedes any stop at the finish.
        public static (CargoFit.Verdict Status, Arrival? Plan) Estimate(
            CargoFit.Feature? declared, IReadOnlyList<Point> route, string confirmedId, long reportMinute)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (route == null) throw new ArgumentNullException(nameof(route));
            if (route.Count == 0) throw new ArgumentException("Empty route.", nameof(route));
            if (reportMinute < 0) throw new ArgumentOutOfRangeException(nameof(reportMinute));
            if (string.IsNullOrWhiteSpace(confirmedId))
                throw new ArgumentException("Missing confirmed ID.", nameof(confirmedId));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int confirmed = -1;
            for (int i = 0; i < route.Count; i++)
            {
                Point point = route[i];
                if (string.IsNullOrWhiteSpace(point.Id) || !ids.Add(point.Id))
                    throw new ArgumentException("Missing or duplicate point ID.", nameof(route));
                if (point.MinTravelMinutes < 0 || point.MaxTravelMinutes < point.MinTravelMinutes ||
                    point.StopMinutes < 0 || (i == 0 && point.MaxTravelMinutes != 0))
                    throw new ArgumentOutOfRangeException(nameof(route), "Invalid travel or stop time.");
                if (point.Id == confirmedId) confirmed = i;
            }
            if (confirmed < 0)
                throw new ArgumentException("Confirmed point outside route.", nameof(confirmedId));

            long earliest = reportMinute;
            long latest = reportMinute;
            checked
            {
                for (int i = confirmed + 1; i < route.Count; i++)
                {
                    Point point = route[i];
                    long stop = i == route.Count - 1 ? 0 : point.StopMinutes;
                    earliest += point.MinTravelMinutes + stop;
                    latest += point.MaxTravelMinutes + stop;
                }
            }
            return (status, new Arrival(earliest, latest));
        }
    }
}
