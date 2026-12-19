using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmSensorGap
    {
        public readonly struct Reading
        {
            public readonly string Id;
            public readonly long Minute;

            public Reading(string id, long minute)
            {
                Id = id;
                Minute = minute;
            }
        }

        public readonly struct Gap
        {
            public readonly long FromMinute;
            public readonly long ToMinute;
            public readonly long ExcessMinutes;

            internal Gap(long from, long to, long excess)
            {
                FromMinute = from;
                ToMinute = to;
                ExcessMinutes = excess;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Gap> Gaps { get; }
            public long TotalExcessMinutes { get; }

            internal Report(List<Gap> gaps, long total)
            {
                Gaps = gaps.AsReadOnly();
                TotalExcessMinutes = total;
            }
        }

        // Receipt closes the last interval and is outside the reading window.
        public static (CargoFit.Verdict Status, Report Result) Analyze(
            CargoFit.Feature? declared, long departure, long receipt, long limitMinutes,
            IReadOnlyList<Reading> readings)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (departure < 0) throw new ArgumentOutOfRangeException(nameof(departure));
            if (receipt <= departure) throw new ArgumentOutOfRangeException(nameof(receipt));
            if (limitMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(limitMinutes));
            if (readings == null) throw new ArgumentNullException(nameof(readings));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Reading>(readings.Count);
            foreach (var reading in readings)
            {
                if (string.IsNullOrWhiteSpace(reading.Id) || !ids.Add(reading.Id))
                    throw new ArgumentException("Reading IDs must be nonblank and unique.", nameof(readings));
                if (reading.Minute < departure || reading.Minute >= receipt)
                    throw new ArgumentOutOfRangeException(nameof(readings));
                ordered.Add(reading);
            }
            ordered.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute)
                : StringComparer.Ordinal.Compare(a.Id, b.Id));

            var gaps = new List<Gap>();
            long previous = departure;
            long total = 0;
            void Checkpoint(long minute)
            {
                long duration = checked(minute - previous);
                if (duration > limitMinutes)
                {
                    long excess = duration - limitMinutes;
                    gaps.Add(new Gap(previous, minute, excess));
                    total = checked(total + excess);
                }
                previous = minute;
            }

            foreach (var reading in ordered) Checkpoint(reading.Minute);
            Checkpoint(receipt);
            return (status, new Report(gaps, total));
        }
    }
}
