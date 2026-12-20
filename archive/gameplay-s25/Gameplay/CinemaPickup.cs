using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaPickup
    {
        public readonly struct Screening
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Screening(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Pickup
        {
            public readonly long StartMinute;
            public readonly long WaitMinutes;
            public readonly long EndMinute;
            public readonly bool FitsGate;

            internal Pickup(long start, long arrival, long end, long close)
            {
                StartMinute = start;
                WaitMinutes = start - arrival;
                EndMinute = end;
                FitsGate = end <= close;
            }
        }

        // One square, in event order. Supply actual screening times, including delays.
        // Invalid schedules throw. A missed gate retains the attempted pickup times.
        public static (CargoFit.Verdict Status, Pickup? Operation) Plan(
            IReadOnlyList<Screening> screenings, long teardownMinutes, long arrivalMinute,
            long loadingMinutes, long gateCloseMinute, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (screenings == null) throw new ArgumentNullException(nameof(screenings));
            if (screenings.Count == 0) throw new ArgumentException("No screenings.", nameof(screenings));
            if (teardownMinutes < 0) throw new ArgumentOutOfRangeException(nameof(teardownMinutes));
            if (arrivalMinute < 0) throw new ArgumentOutOfRangeException(nameof(arrivalMinute));
            if (loadingMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(loadingMinutes));
            if (gateCloseMinute < 0) throw new ArgumentOutOfRangeException(nameof(gateCloseMinute));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long lastEnd = 0;
            foreach (var show in screenings)
            {
                if (string.IsNullOrWhiteSpace(show.Id) || show.Id != show.Id.Trim() || !ids.Add(show.Id))
                    throw new ArgumentException("Invalid or duplicate screening ID.", nameof(screenings));
                if (show.StartMinute < lastEnd || show.EndMinute <= show.StartMinute)
                    throw new ArgumentException("Invalid screening interval or order.", nameof(screenings));
                lastEnd = show.EndMinute;
            }

            checked
            {
                long start = Math.Max(arrivalMinute, lastEnd + teardownMinutes);
                return (verdict, new Pickup(start, arrivalMinute, start + loadingMinutes, gateCloseMinute));
            }
        }
    }
}
