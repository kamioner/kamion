using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileRamp
    {
        public readonly struct Booking
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Booking(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        // Absolute simulation minutes, [open, close). Busy periods may cross either boundary.
        // Invalid schedules throw after the cargo gate. Compatible + null means no slot.
        public static (CargoFit.Verdict Verdict, Booking? Slot) FindFirst(
            CargoFit.Feature? declared, string requestId, long open, long close,
            long arrival, long duration, IReadOnlyList<Booking> busy)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(requestId)) throw new ArgumentException("Missing ID", nameof(requestId));
            if (open < 0) throw new ArgumentOutOfRangeException(nameof(open));
            if (close <= open) throw new ArgumentOutOfRangeException(nameof(close));
            if (arrival < 0) throw new ArgumentOutOfRangeException(nameof(arrival));
            if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));
            if (busy == null) throw new ArgumentNullException(nameof(busy));

            var ids = new HashSet<string>(StringComparer.Ordinal) { requestId };
            var ordered = new List<Booking>(busy.Count);
            foreach (var item in busy)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Missing or duplicate booking ID", nameof(busy));
                if (item.StartMinute < 0 || item.EndMinute <= item.StartMinute)
                    throw new ArgumentException("Invalid booking interval", nameof(busy));
                ordered.Add(item);
            }

            ordered.Sort((a, b) =>
            {
                int time = a.StartMinute.CompareTo(b.StartMinute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            long start = Math.Max(open, arrival);
            foreach (var item in ordered)
            {
                if (item.StartMinute >= close || item.StartMinute - start >= duration)
                    break;
                // Keep the furthest occupied end even for nested or adjacent bookings.
                start = Math.Max(start, item.EndMinute);
            }

            if (close - start < duration) return (fit.Status, null);
            return (fit.Status, new Booking(requestId, start, checked(start + duration)));
        }
    }
}
