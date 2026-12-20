using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourConvoy
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long UntilMinute;

            public Window(string id, long fromMinute, long untilMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
            }
        }

        public sealed class Passage
        {
            public string WindowId { get; }
            public long DepartureMinute { get; }
            public long FinishMinute { get; }
            public long TruckWaitMinutes { get; }
            public long PilotWaitMinutes { get; }

            internal Passage(string id, long departure, long duration, long truck, long pilot)
            {
                WindowId = id;
                DepartureMinute = departure;
                FinishMinute = checked(departure + duration);
                TruckWaitMinutes = departure - truck;
                PilotWaitMinutes = departure - pilot;
            }
        }

        public enum Status { CargoRejected, InvalidInput, NoWindow, Scheduled }

        // Continuous simulation minutes. Only Scheduled supplies a passage.
        public static (CargoFit.Verdict Fit, Status State, Passage Trip) Plan(
            CargoFit.Feature? declared, long truckArrivalMinute, long pilotArrivalMinute,
            long durationMinutes, IReadOnlyList<Window> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoRejected, null);

            if (truckArrivalMinute < 0 || pilotArrivalMinute < 0 || durationMinutes <= 0 || windows == null)
                return (fit, Status.InvalidInput, null);

            long ready = Math.Max(truckArrivalMinute, pilotArrivalMinute);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long earliest = 0;
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id) ||
                    window.FromMinute < 0 || window.UntilMinute <= window.FromMinute)
                    return (fit, Status.InvalidInput, null);

                long start = Math.Max(ready, window.FromMinute);
                // Compare remaining time before adding duration, even near long.MaxValue.
                if (window.UntilMinute - start < durationMinutes)
                    continue;

                if (bestId == null || start < earliest ||
                    (start == earliest && string.CompareOrdinal(window.Id, bestId) < 0))
                {
                    earliest = start;
                    bestId = window.Id;
                }
            }

            if (bestId == null)
                return (fit, Status.NoWindow, null);

            return (fit, Status.Scheduled, new Passage(bestId, earliest, durationMinutes,
                truckArrivalMinute, pilotArrivalMinute));
        }
    }
}
