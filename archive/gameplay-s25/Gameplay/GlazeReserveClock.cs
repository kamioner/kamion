using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeReserveClock
    {
        public enum Refusal { InsufficientStock, Inactive, QuantityMismatch }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long Minute, Boxes;
            // Null denotes pickup. A reservation specifies its absolute exclusive end.
            public readonly long? Until;

            public Entry(string id, long minute, long boxes, long? until = null)
            {
                Id = id;
                Minute = minute;
                Boxes = boxes;
                Until = until;
            }
        }

        public sealed class Snapshot
        {
            public readonly long Free, Reserved, Issued;
            public readonly IReadOnlyList<(int Index, Refusal Reason)> Refusals;

            internal Snapshot(long free, long reserved, long issued, List<(int, Refusal)> refusals)
            {
                Free = free;
                Reserved = reserved;
                Issued = issued;
                Refusals = refusals.AsReadOnly();
            }
        }

        // Validate the entire chronological log, but replay only through minute (inclusive).
        // Equal-minute entries retain input order. Refusal indices are zero-based.
        public static (CargoFit.Verdict Status, Snapshot Result) Replay(
            CargoFit.Feature? declared, long stock, long minute, IReadOnlyList<Entry> entries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));
            if (minute < 0) throw new ArgumentOutOfRangeException(nameof(minute));
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var defined = new HashSet<string>(StringComparer.Ordinal);
            var active = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var deadlines = new SortedSet<Entry>(Comparer<Entry>.Create((a, b) =>
            {
                int order = Nullable.Compare(a.Until, b.Until);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            }));
            var refused = new List<(int, Refusal)>();
            long free = stock, issued = 0, previous = 0;

            void Expire(long now)
            {
                while (deadlines.Count > 0 && deadlines.Min.Until.Value <= now)
                {
                    Entry expired = deadlines.Min;
                    deadlines.Remove(expired);
                    active.Remove(expired.Id);
                    free = checked(free + expired.Boxes);
                }
            }

            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (string.IsNullOrWhiteSpace(e.Id) || e.Minute < previous || e.Boxes <= 0 ||
                    (e.Until.HasValue && (e.Until.Value <= e.Minute || !defined.Add(e.Id))))
                    throw new ArgumentException($"Invalid entry at index {i}.", nameof(entries));
                previous = e.Minute;
                if (e.Minute > minute) continue;

                Expire(e.Minute);
                if (e.Until.HasValue)
                {
                    if (e.Boxes > free)
                    {
                        refused.Add((i, Refusal.InsufficientStock));
                        continue;
                    }
                    free -= e.Boxes;
                    active.Add(e.Id, e);
                    deadlines.Add(e);
                }
                else if (!active.TryGetValue(e.Id, out Entry hold))
                    refused.Add((i, Refusal.Inactive));
                else if (e.Boxes != hold.Boxes)
                    refused.Add((i, Refusal.QuantityMismatch));
                else
                {
                    active.Remove(e.Id);
                    deadlines.Remove(hold);
                    issued = checked(issued + hold.Boxes);
                }
            }

            Expire(minute);
            return (status, new Snapshot(free, checked(stock - free - issued), issued, refused));
        }
    }
}
