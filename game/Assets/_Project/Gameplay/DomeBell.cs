using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeBell
    {
        public readonly struct Ban
        {
            public readonly string Id;
            public readonly long From, Until;

            public Ban(string id, long from, long until)
            {
                Id = id;
                From = from;
                Until = until;
            }
        }

        public readonly struct Slot
        {
            public readonly long Start, WaitMinutes;

            internal Slot(long start, long arrival)
            {
                Start = start;
                WaitMinutes = start - arrival;
            }
        }

        // Continuous simulation minutes, half-open intervals. Compatible + null means no slot.
        public static (CargoFit.Verdict Status, Slot? Unloading) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            long opens, long closes, IReadOnlyList<Ban> bans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (arrival < 0) throw new ArgumentOutOfRangeException(nameof(arrival));
            if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));
            if (opens < 0) throw new ArgumentOutOfRangeException(nameof(opens));
            if (closes <= opens) throw new ArgumentOutOfRangeException(nameof(closes));
            if (bans == null) throw new ArgumentNullException(nameof(bans));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Ban>(bans.Count);
            foreach (var ban in bans)
            {
                if (string.IsNullOrWhiteSpace(ban.Id) || !ids.Add(ban.Id))
                    throw new ArgumentException("Expected unique nonblank ban IDs.", nameof(bans));
                if (ban.From < 0 || ban.Until <= ban.From)
                    throw new ArgumentOutOfRangeException(nameof(bans));
                ordered.Add(ban);
            }
            ordered.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            // Jump over the union of bans. Compare differences to avoid overflowing start + duration.
            long start = Math.Max(arrival, opens);
            foreach (var ban in ordered)
            {
                if (ban.From >= closes || ban.From - start >= duration) break;
                start = Math.Max(start, ban.Until);
            }
            if (closes - start < duration) return (status, null);
            return (status, new Slot(start, arrival));
        }
    }
}
