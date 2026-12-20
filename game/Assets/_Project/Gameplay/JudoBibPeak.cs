using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoBibPeak
    {
        public readonly struct Reservation
        {
            public readonly string Id, ColorId;
            public readonly long FromMinute, ToMinute;
            public readonly int Count;

            public Reservation(string id, string colorId, long fromMinute, long toMinute, int count)
            {
                Id = id;
                ColorId = colorId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Count = count;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Success }

        // Every color needs a stock entry, including colors with zero stock.
        public static (Status State, IReadOnlyList<(string ColorId, long Peak, long ToDeliver)> Rows)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<(string ColorId, int Count)> stock,
                IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (stock == null || reservations == null) return (Status.InvalidData, null);

            var colors = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.ColorId) || item.Count < 0 ||
                    colors.ContainsKey(item.ColorId))
                    return (Status.InvalidData, null);
                colors.Add(item.ColorId, item.Count);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, Reservation Booking, bool Issue)>();
            if (reservations.Count > int.MaxValue / 2) return (Status.InvalidData, null);
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    r.ColorId == null || !colors.ContainsKey(r.ColorId) ||
                    r.FromMinute < 0 || r.ToMinute <= r.FromMinute || r.Count <= 0)
                    return (Status.InvalidData, null);
                events.Add((r.FromMinute, r, true));
                events.Add((r.ToMinute, r, false));
            }

            events.Sort((a, b) =>
            {
                int order = a.Minute.CompareTo(b.Minute);
                if (order != 0) return order;
                order = a.Issue.CompareTo(b.Issue); // Returns precede issues for [from, to).
                return order != 0 ? order : string.CompareOrdinal(a.Booking.Id, b.Booking.Id);
            });

            // Both reservation count and quantity are bounded by Int32, so their product fits Int64.
            var totals = new Dictionary<string, (long Active, long Peak)>(StringComparer.Ordinal);
            foreach (var e in events)
            {
                var r = e.Booking;
                totals.TryGetValue(r.ColorId, out var current);
                long active = current.Active + (e.Issue ? r.Count : -r.Count);
                totals[r.ColorId] = (active, Math.Max(active, current.Peak));
            }

            var rows = new List<(string, long, long)>(colors.Count);
            foreach (var color in colors)
            {
                totals.TryGetValue(color.Key, out var total);
                rows.Add((color.Key, total.Peak, Math.Max(0L, total.Peak - color.Value)));
            }
            return (Status.Success, rows.AsReadOnly());
        }
    }
}
