using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleRacketLoan
    {
        public readonly struct Reservation
        {
            public readonly string Id, SizeId;
            public readonly long FromMinute, ToMinute, Count;

            public Reservation(string id, string sizeId, long fromMinute, long toMinute, long count)
            {
                Id = id;
                SizeId = sizeId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Count = count;
            }
        }

        // One hall. Stock declares all sizes, including those with zero rackets.
        // Invalid data throws ArgumentException, unrepresentable peaks throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string SizeId, long Peak, long ToDeliver)> Rows)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<(string SizeId, long Count)> stock,
                IReadOnlyList<Reservation> reservations)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (reservations == null) throw new ArgumentNullException(nameof(reservations));

            var sizes = new SortedDictionary<string, SizeSchedule>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.SizeId) || item.Count < 0 || sizes.ContainsKey(item.SizeId))
                    throw new ArgumentException("Expected unique size IDs and nonnegative stock.", nameof(stock));
                sizes.Add(item.SizeId, new SizeSchedule(item.Count));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    string.IsNullOrWhiteSpace(r.SizeId) || !sizes.TryGetValue(r.SizeId, out var schedule) ||
                    r.FromMinute < 0 || r.ToMinute <= r.FromMinute || r.Count <= 0)
                    throw new ArgumentException("Invalid reservation: " + r.Id, nameof(reservations));

                schedule.Events.Add((r.FromMinute, r.Count, r.Id));
                schedule.Events.Add((r.ToMinute, -r.Count, r.Id));
            }

            var rows = new List<(string, long, long)>(sizes.Count);
            foreach (var pair in sizes)
            {
                long peak = pair.Value.Peak();
                rows.Add((pair.Key, peak, Math.Max(0L, peak - pair.Value.Stock)));
            }
            return (status, rows.AsReadOnly());
        }

        private sealed class SizeSchedule
        {
            public readonly long Stock;
            public readonly List<(long Minute, long Delta, string Id)> Events = new List<(long, long, string)>();

            public SizeSchedule(long stock) => Stock = stock;

            public long Peak()
            {
                Events.Sort((a, b) =>
                {
                    int time = a.Minute.CompareTo(b.Minute);
                    if (time != 0) return time;
                    // Half-open intervals release rackets before any new issue.
                    int phase = Math.Sign(a.Delta).CompareTo(Math.Sign(b.Delta));
                    return phase != 0 ? phase : string.CompareOrdinal(a.Id, b.Id);
                });

                long active = 0, peak = 0;
                foreach (var e in Events)
                {
                    active = checked(active + e.Delta);
                    peak = Math.Max(peak, active);
                }
                return peak;
            }
        }
    }
}
