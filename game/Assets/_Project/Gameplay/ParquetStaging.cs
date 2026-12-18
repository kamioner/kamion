using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetStaging
    {
        public enum Status { InvalidData, Unknown, Incompatible, Feasible, Infeasible }

        // One uniquely identified reservation for a batch of pallets, [FromMinute, ToMinute).
        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly long FromMinute, ToMinute, Pallets;

            public Reservation(string id, long fromMinute, long toMinute, long pallets)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Pallets = pallets;
            }
        }

        public readonly struct Overload
        {
            public readonly long FromMinute, ToMinute, MaxShortage;

            internal Overload(long from, long to, long shortage)
            {
                FromMinute = from;
                ToMinute = to;
                MaxShortage = shortage;
            }
        }

        public static (Status Status, long? Peak, Overload? FirstOverload) Evaluate(
            CargoFit.Feature? declared, long capacity, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (capacity < 0 || reservations == null)
                return (Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var changes = new SortedDictionary<long, long>();
            try
            {
                foreach (var r in reservations)
                {
                    if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) || r.Pallets <= 0 ||
                        r.FromMinute < 0 || r.ToMinute <= r.FromMinute)
                        return (Status.InvalidData, null, null);

                    // Apply only the net change at a boundary, even during a full exchange.
                    changes.TryGetValue(r.FromMinute, out long start);
                    changes.TryGetValue(r.ToMinute, out long end);
                    changes[r.FromMinute] = checked(start + r.Pallets);
                    changes[r.ToMinute] = checked(end - r.Pallets);
                }

                long occupied = 0, peak = 0, shortage = 0, from = 0;
                Overload? first = null;
                foreach (var change in changes)
                {
                    occupied = checked(occupied + change.Value);
                    peak = Math.Max(peak, occupied);
                    if (first.HasValue) continue;

                    if (occupied > capacity)
                    {
                        if (shortage == 0) from = change.Key;
                        shortage = Math.Max(shortage, occupied - capacity);
                    }
                    else if (shortage > 0)
                    {
                        first = new Overload(from, change.Key, shortage);
                    }
                }

                return (first.HasValue ? Status.Infeasible : Status.Feasible, peak, first);
            }
            catch (OverflowException)
            {
                return (Status.InvalidData, null, null);
            }
        }
    }
}
