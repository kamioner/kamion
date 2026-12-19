using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfRain
    {
        public readonly struct Shower
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Shower(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public enum Status { BlockedByCargo, InvalidData, TimeOverflow, Completed }

        // Continuous simulation minutes. Only Completed carries a schedule.
        public static (CargoFit.Verdict Fit, Status State, (long EndMinute, long PauseMinutes)? Schedule)
            Calculate(CargoFit.Feature? declared, long startMinute, long workMinutes,
                IReadOnlyList<Shower> showers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.BlockedByCargo, null);
            if (startMinute < 0 || workMinutes < 0 || showers == null)
                return (fit, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Shower>(showers.Count);
            foreach (var rain in showers)
            {
                if (string.IsNullOrWhiteSpace(rain.Id) || !ids.Add(rain.Id) ||
                    rain.FromMinute < 0 || rain.ToMinute <= rain.FromMinute)
                    return (fit, Status.InvalidData, null);
                ordered.Add(rain);
            }

            if (workMinutes > long.MaxValue - startMinute)
                return (fit, Status.TimeOverflow, null);
            long dryEnd = startMinute + workMinutes;
            if (workMinutes == 0)
                return (fit, Status.Completed, (dryEnd, 0L));

            ordered.Sort((a, b) =>
            {
                int time = a.FromMinute.CompareTo(b.FromMinute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            long end = dryEnd;
            long coveredUntil = startMinute;
            foreach (var rain in ordered)
            {
                if (rain.FromMinute >= end) break;
                // Count only the part after arrival and outside previously counted rain.
                long from = Math.Max(coveredUntil, rain.FromMinute);
                if (rain.ToMinute <= from) continue;
                long pause = rain.ToMinute - from;
                if (pause > long.MaxValue - end)
                    return (fit, Status.TimeOverflow, null);
                end += pause;
                coveredUntil = rain.ToMinute;
            }
            return (fit, Status.Completed, (end, end - dryEnd));
        }
    }
}
