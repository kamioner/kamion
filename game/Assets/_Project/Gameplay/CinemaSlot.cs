using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaSlot
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long From, To;

            public Window(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public enum Outcome { InvalidData, NoSlot, Scheduled }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Cargo;
            public readonly Outcome? Status;
            public readonly long? Start, End;

            internal Result(CargoFit.Verdict cargo, Outcome? status = null,
                long? start = null, long? end = null)
            {
                Cargo = cargo;
                Status = status;
                Start = start;
                End = end;
            }
        }

        // Continuous simulation minutes, [From, To). Touching hours keep the same site open.
        public static Result Find(CargoFit.Feature? declared, long ready, long dusk, long duration,
            IReadOnlyList<Window> hours, IReadOnlyList<Window> reservations)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible) return new Result(cargo);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (ready < 0 || dusk < 0 || duration <= 0 ||
                !TryMerge(hours, ids, out var open) ||
                !TryMerge(reservations, ids, out var busy))
                return new Result(cargo, Outcome.InvalidData);

            long earliest = Math.Max(ready, dusk);
            int i = 0;
            foreach (var period in open)
            {
                long start = Math.Max(earliest, period.From);
                if (start >= period.To) continue;

                // Keep a reservation spanning multiple opening periods for the next pass.
                while (i < busy.Count && busy[i].From < period.To)
                {
                    var block = busy[i];
                    if (block.From - start >= duration)
                        return new Result(cargo, Outcome.Scheduled, start, start + duration);

                    start = Math.Max(start, block.To);
                    if (start >= period.To) break;
                    i++;
                }

                // Subtraction proves the end is representable before adding duration.
                if (period.To - start >= duration)
                    return new Result(cargo, Outcome.Scheduled, start, start + duration);
            }
            return new Result(cargo, Outcome.NoSlot);
        }

        private static bool TryMerge(IReadOnlyList<Window> source, HashSet<string> ids,
            out List<Window> merged)
        {
            merged = new List<Window>();
            if (source == null) return false;
            var sorted = new List<Window>();
            foreach (var w in source)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || w.Id.Trim() != w.Id || !ids.Add(w.Id) ||
                    w.From < 0 || w.To <= w.From) return false;
                sorted.Add(w);
            }

            sorted.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From) : string.CompareOrdinal(a.Id, b.Id));
            foreach (var w in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || merged[last].To < w.From)
                    merged.Add(w);
                else if (w.To > merged[last].To)
                    merged[last] = new Window(merged[last].Id, merged[last].From, w.To);
            }
            return true;
        }
    }
}
