using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Contract times are absolute simulation minutes. All intervals are [start, end).
    public static class OrchardWindHold
    {
        public enum Status { InvalidData, NoSlot, Scheduled }

        public readonly struct Hold
        {
            public readonly string Id;
            public readonly long Start, End;

            public Hold(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? Start, End, WaitMinutes;

            internal Result(Status state, long? start = null, long? end = null, long? wait = null)
            {
                State = state;
                Start = start;
                End = end;
                WaitMinutes = wait;
            }
        }

        public static (CargoFit.Verdict Verdict, Result? Operation) Find(
            CargoFit.Feature? declared, long arrival, long open, long close, long duration,
            IReadOnlyList<Hold> holds)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (arrival < 0 || open < 0 || close <= open || duration <= 0 || holds == null)
                return (verdict, new Result(Status.InvalidData));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Hold>(holds.Count);
            foreach (var hold in holds)
            {
                if (string.IsNullOrWhiteSpace(hold.Id) || !ids.Add(hold.Id) ||
                    hold.Start < 0 || hold.End <= hold.Start)
                    return (verdict, new Result(Status.InvalidData));
                ordered.Add(hold);
            }

            ordered.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start)
                : StringComparer.Ordinal.Compare(a.Id, b.Id));

            long start = Math.Max(arrival, open);
            foreach (var hold in ordered)
            {
                if (hold.End <= start) continue;
                // Compare gaps before adding duration, even near long.MaxValue.
                if (hold.Start - start >= duration) break;
                start = hold.End;
            }

            if (close - start < duration)
                return (verdict, new Result(Status.NoSlot));

            return (verdict, new Result(Status.Scheduled, start, start + duration, start - arrival));
        }
    }
}
