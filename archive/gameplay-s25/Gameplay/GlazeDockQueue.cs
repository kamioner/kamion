using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeDockQueue
    {
        public readonly struct Booking
        {
            public readonly string Id;
            public readonly long Arrival, Open, Close, Duration;
            internal long Ready => Math.Max(Arrival, Open);

            public Booking(string id, long arrival, long open, long close, long duration)
            {
                Id = id;
                Arrival = arrival;
                Open = open;
                Close = close;
                Duration = duration;
            }
        }

        // All times are simulation minutes. A null finish means rejection at Decision.
        public readonly struct Event
        {
            public readonly string Id;
            public readonly long Decision, Wait;
            public readonly long? Finish;

            internal Event(Booking booking, long decision, long? finish)
            {
                Id = booking.Id;
                Decision = decision;
                Wait = decision - booking.Arrival;
                Finish = finish;
            }
        }

        public static (CargoFit.Verdict Status, IReadOnlyList<Event> Schedule) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Booking> bookings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (bookings == null) throw new ArgumentNullException(nameof(bookings));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var pending = new List<Booking>(bookings.Count);
            foreach (var b in bookings)
            {
                if (string.IsNullOrWhiteSpace(b.Id) || !ids.Add(b.Id))
                    throw new ArgumentException("Expected a unique, nonblank booking ID.", nameof(bookings));
                if (b.Arrival < 0 || b.Open < 0 || b.Close <= b.Open || b.Duration <= 0)
                    throw new ArgumentOutOfRangeException(nameof(bookings));
                pending.Add(b);
            }

            pending.Sort((a, b) => a.Ready.CompareTo(b.Ready));
            var ready = new SortedSet<Booking>(Comparer<Booking>.Create((a, b) =>
            {
                int order = a.Close.CompareTo(b.Close);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            }));

            var events = new List<Event>(pending.Count);
            long now = 0;
            int next = 0;
            while (next < pending.Count || ready.Count > 0)
            {
                if (ready.Count == 0) now = pending[next].Ready;
                while (next < pending.Count && pending[next].Ready <= now)
                    ready.Add(pending[next++]);

                var current = ready.Min;
                ready.Remove(current);
                // Compare before adding so even an impossible finish beyond Int64 is safe.
                if (current.Duration > current.Close - now)
                {
                    events.Add(new Event(current, now, null));
                    continue;
                }

                long finish = checked(now + current.Duration);
                events.Add(new Event(current, now, finish));
                now = finish;
            }
            return (fit.Status, events.AsReadOnly());
        }
    }
}
