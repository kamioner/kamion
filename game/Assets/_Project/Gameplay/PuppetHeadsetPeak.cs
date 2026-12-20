using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetHeadsetPeak
    {
        public readonly struct Reservation
        {
            public readonly string Id, SizeId;
            public readonly long FromMinute, UntilMinute, Count;

            public Reservation(string id, string sizeId, long fromMinute, long untilMinute, long count)
            {
                Id = id;
                SizeId = sizeId;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Count = count;
            }
        }

        // Invalid data throws. A failed pallet check leaves the result absent.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string SizeId, long Peak, long Extra)> Rows)
            Calculate(CargoFit.Feature? declared, IEnumerable<(string SizeId, long Count)> stock,
                IEnumerable<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (reservations == null) throw new ArgumentNullException(nameof(reservations));

            var sizes = new SortedDictionary<string, SizeState>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.SizeId) || item.Count < 0)
                    throw new ArgumentException("Invalid size or stock count.", nameof(stock));
                sizes.Add(item.SizeId, new SizeState(item.Count));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, bool Issue, Reservation Booking)>();
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    r.SizeId == null || !sizes.ContainsKey(r.SizeId) ||
                    r.FromMinute < 0 || r.UntilMinute <= r.FromMinute || r.Count <= 0)
                    throw new ArgumentException("Invalid reservation.", nameof(reservations));

                events.Add((r.FromMinute, true, r));
                events.Add((r.UntilMinute, false, r));
            }

            events.Sort((a, b) =>
            {
                int order = a.Minute.CompareTo(b.Minute);
                if (order != 0) return order;
                order = a.Issue.CompareTo(b.Issue); // Returns first for [from, until).
                return order != 0 ? order : string.CompareOrdinal(a.Booking.Id, b.Booking.Id);
            });

            foreach (var e in events)
            {
                var size = sizes[e.Booking.SizeId];
                size.Active = checked(size.Active + (e.Issue ? e.Booking.Count : -e.Booking.Count));
                size.Peak = Math.Max(size.Peak, size.Active);
            }

            var rows = new List<(string, long, long)>(sizes.Count);
            foreach (var pair in sizes)
            {
                var size = pair.Value;
                rows.Add((pair.Key, size.Peak, Math.Max(0L, size.Peak - size.Stock)));
            }
            return (fit.Status, rows.AsReadOnly());
        }

        private sealed class SizeState
        {
            public readonly long Stock;
            public long Active, Peak;

            public SizeState(long stock) => Stock = stock;
        }
    }
}
