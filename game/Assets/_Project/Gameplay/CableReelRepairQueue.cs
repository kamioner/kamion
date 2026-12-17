using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelRepairQueue
    {
        public enum Outcome { NotEvaluated, InvalidData, NoSolution, Scheduled }

        public readonly struct Repair
        {
            public readonly string Id;
            public readonly long ArrivalMinute, DurationMinutes, DueMinute;

            public Repair(string id, long arrivalMinute, long durationMinutes, long dueMinute)
            {
                Id = id;
                ArrivalMinute = arrivalMinute;
                DurationMinutes = durationMinutes;
                DueMinute = dueMinute;
            }
        }

        public readonly struct Slot
        {
            public readonly string Id;
            public readonly long StartMinute, EndMinute, LateMinutes;

            internal Slot(Repair repair, long start, long end)
            {
                Id = repair.Id;
                StartMinute = start;
                EndMinute = end;
                LateMinutes = Math.Max(0L, end - repair.DueMinute);
            }
        }

        // Deadlines are soft. Each reel occurs once and occupies [start, end).
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Slot> Slots) Schedule(
            CargoFit.Feature? declared, IReadOnlyList<Repair> repairs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, Array.Empty<Slot>());
            if (repairs == null)
                return (fit, Outcome.InvalidData, Array.Empty<Slot>());
            if (repairs.Count == 0)
                return (fit, Outcome.NoSolution, Array.Empty<Slot>());

            var arrivals = new Repair[repairs.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < arrivals.Length; i++)
            {
                var job = repairs[i];
                if (string.IsNullOrWhiteSpace(job.Id) || !ids.Add(job.Id) ||
                    job.ArrivalMinute < 0 || job.DurationMinutes <= 0 || job.DueMinute < 0)
                    return (fit, Outcome.InvalidData, Array.Empty<Slot>());
                arrivals[i] = job;
            }

            Array.Sort(arrivals, (a, b) => a.ArrivalMinute.CompareTo(b.ArrivalMinute));
            var ready = new SortedSet<Repair>(Comparer<Repair>.Create((a, b) =>
            {
                int order = a.DueMinute.CompareTo(b.DueMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            }));

            var slots = new Slot[arrivals.Length];
            long now = 0;
            int next = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (ready.Count == 0)
                    now = Math.Max(now, arrivals[next].ArrivalMinute);
                while (next < arrivals.Length && arrivals[next].ArrivalMinute <= now)
                    ready.Add(arrivals[next++]);

                var job = ready.Min;
                ready.Remove(job);
                if (job.DurationMinutes > long.MaxValue - now)
                    return (fit, Outcome.InvalidData, Array.Empty<Slot>());

                long end = now + job.DurationMinutes;
                slots[i] = new Slot(job, now, end);
                now = end;
            }
            return (fit, Outcome.Scheduled, Array.AsReadOnly(slots));
        }
    }
}
