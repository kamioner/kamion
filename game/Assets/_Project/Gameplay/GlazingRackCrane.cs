using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackCrane
    {
        public enum Outcome { InvalidInput, NoSlot, Reserved }

        public readonly struct Rack
        {
            public readonly string Id;
            public readonly int ServiceMinutes;

            public Rack(string id, int serviceMinutes)
            {
                Id = id;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Interval
        {
            public readonly int Start;
            public readonly int End;

            public Interval(int start, int end)
            {
                Start = start;
                End = end;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly int TotalMinutes;
            public readonly Interval? Slot;

            internal Result(int totalMinutes, Interval? slot)
            {
                Status = slot.HasValue ? Outcome.Reserved : Outcome.NoSlot;
                TotalMinutes = totalMinutes;
                Slot = slot;
            }
        }

        // Minuty symulacji [Start, End). Przerwy należą do zmiany i mogą się pokrywać.
        public static Result Reserve(int arrival, Interval shift, IReadOnlyList<Interval> breaks,
            IReadOnlyList<Rack> racks)
        {
            if (arrival < 0 || shift.Start < 0 || shift.End <= shift.Start ||
                breaks == null || racks == null || racks.Count == 0)
                return default;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int total = 0;
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || !ids.Add(rack.Id) ||
                    rack.ServiceMinutes <= 0 || rack.ServiceMinutes > int.MaxValue - total)
                    return default;
                total += rack.ServiceMinutes;
            }

            var sorted = new Interval[breaks.Count];
            for (int i = 0; i < sorted.Length; i++)
            {
                var pause = breaks[i];
                if (pause.Start < shift.Start || pause.End > shift.End || pause.Start >= pause.End)
                    return default;
                sorted[i] = pause;
            }
            Array.Sort(sorted, (a, b) => a.Start.CompareTo(b.Start));

            int start = Math.Max(arrival, shift.Start);
            foreach (var pause in sorted)
            {
                // Porównanie długości luki przed dodawaniem chroni koniec przed przepełnieniem.
                if (pause.Start - start >= total)
                    break;
                start = Math.Max(start, pause.End);
            }

            if (shift.End - start < total)
                return new Result(total, null);
            return new Result(total, new Interval(start, start + total));
        }
    }
}
