using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleGate
    {
        // Absolute simulation minutes, [Start, End). IDs are unique across the schedule.
        public readonly struct Period
        {
            public readonly string Id;
            public readonly long Start, End;

            public Period(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoSlot, Scheduled }

        public readonly struct Stay
        {
            public readonly long Entry, UnloadStart, ExitStart, Departure;

            internal Stay(long entry, long enter, long unload, long exit)
            {
                Entry = entry;
                UnloadStart = entry + enter;
                ExitStart = UnloadStart + unload;
                Departure = ExitStart + exit;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Stay? Visit) Plan(
            CargoFit.Feature? declared, long arrival, long enter, long unload, long exit,
            IReadOnlyList<Period> deliveries, IReadOnlyList<Period> closures)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (arrival < 0 || enter <= 0 || unload <= 0 || exit <= 0 ||
                long.MaxValue - arrival - enter < unload ||
                long.MaxValue - arrival - enter - unload < exit ||
                !TryMerge(deliveries, ids, out var windows) ||
                !TryMerge(closures, ids, out var bans))
                return (fit, Outcome.InvalidData, null);

            long duration = enter + unload + exit;
            int index = 0;
            foreach (var window in windows)
            {
                long start = Math.Max(arrival, window.Start);
                // Keep a ban spanning several windows until its end is behind us.
                while (window.End - start >= duration)
                {
                    if (index == bans.Count || bans[index].Start - start >= duration)
                        return (fit, Outcome.Scheduled, new Stay(start, enter, unload, exit));

                    start = Math.Max(start, bans[index].End);
                    if (start >= window.End) break;
                    index++;
                }
            }
            return (fit, Outcome.NoSlot, null);
        }

        private static bool TryMerge(IReadOnlyList<Period> input, HashSet<string> ids,
            out List<Period> merged)
        {
            merged = new List<Period>();
            if (input == null) return false;
            foreach (var period in input)
            {
                if (string.IsNullOrWhiteSpace(period.Id) || !ids.Add(period.Id) ||
                    period.Start < 0 || period.End <= period.Start)
                    return false;
                merged.Add(period);
            }

            merged.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));
            int count = 0;
            for (int i = 0; i < merged.Count; i++)
            {
                var next = merged[i];
                if (count == 0 || merged[count - 1].End < next.Start)
                    merged[count++] = next;
                else
                {
                    var previous = merged[count - 1];
                    merged[count - 1] = new Period(previous.Id, previous.Start,
                        Math.Max(previous.End, next.End));
                }
            }
            merged.RemoveRange(count, merged.Count - count);
            return true;
        }
    }
}
