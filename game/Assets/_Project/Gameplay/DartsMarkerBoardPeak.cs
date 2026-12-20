using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsMarkerBoardPeak
    {
        public readonly struct Reservation
        {
            public readonly string Id, SizeId;
            public readonly long FromMinute, UntilMinute, Quantity;

            public Reservation(string id, string sizeId, long fromMinute, long untilMinute, long quantity)
            {
                Id = id;
                SizeId = sizeId;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Quantity = quantity;
            }
        }

        // Include every size in stock, even when the venue owns zero boards.
        // A blocked vehicle yields null rows. Invalid input and overflow throw.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string SizeId, long Peak, long ToDeliver)> Rows)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<(string SizeId, long Quantity)> stock,
                IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (reservations == null) throw new ArgumentNullException(nameof(reservations));

            var sizes = new SortedDictionary<string, (long Stock, long Active, long Peak)>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.SizeId) || item.Quantity < 0 || sizes.ContainsKey(item.SizeId))
                    throw new ArgumentException("Expected unique size IDs and nonnegative stock.", nameof(stock));
                sizes.Add(item.SizeId, (item.Quantity, 0, 0));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, bool Issue, Reservation Booking)>();
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    r.SizeId == null || !sizes.ContainsKey(r.SizeId) ||
                    r.FromMinute < 0 || r.UntilMinute <= r.FromMinute || r.Quantity <= 0)
                    throw new ArgumentException("Invalid or duplicate reservation: " + r.Id, nameof(reservations));

                events.Add((r.FromMinute, true, r));
                events.Add((r.UntilMinute, false, r));
            }

            events.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                if (time != 0) return time;
                int phase = a.Issue.CompareTo(b.Issue); // Returns precede issues for [from, until).
                return phase != 0 ? phase : string.CompareOrdinal(a.Booking.Id, b.Booking.Id);
            });

            foreach (var e in events)
            {
                var r = e.Booking;
                var state = sizes[r.SizeId];
                state.Active = checked(state.Active + (e.Issue ? r.Quantity : -r.Quantity));
                state.Peak = Math.Max(state.Peak, state.Active);
                sizes[r.SizeId] = state;
            }

            var rows = new List<(string, long, long)>();
            foreach (var pair in sizes)
            {
                var state = pair.Value;
                rows.Add((pair.Key, state.Peak, Math.Max(0, state.Peak - state.Stock)));
            }
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
