using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialBench
    {
        public enum Outcome { InvalidData, NoCompatibleBench, Ready, Late }

        public readonly struct Mechanism
        {
            public readonly string Id, TypeId;
            public readonly long ArrivalMinute, RepairMinutes;

            public Mechanism(string id, string typeId, long arrivalMinute, long repairMinutes)
            {
                Id = id;
                TypeId = typeId;
                ArrivalMinute = arrivalMinute;
                RepairMinutes = repairMinutes;
            }
        }

        public readonly struct Bench
        {
            public readonly string Id, TypeId;
            public readonly long FreeFromMinute;

            public Bench(string id, string typeId, long freeFromMinute)
            {
                Id = id;
                TypeId = typeId;
                FreeFromMinute = freeFromMinute;
            }
        }

        public readonly struct Assignment
        {
            public readonly string MechanismId, BenchId;
            public readonly long StartMinute, EndMinute;

            internal Assignment(string mechanismId, string benchId, long start, long end)
            {
                MechanismId = mechanismId;
                BenchId = benchId;
                StartMinute = start;
                EndMinute = end;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Assignment> Assignments { get; }
            public long LastRepairMinute { get; }
            public long SlackMinutes { get; }

            internal Plan(Assignment[] assignments, long last, long pickup)
            {
                Assignments = Array.AsReadOnly(assignments);
                LastRepairMinute = last;
                SlackMinutes = pickup - last;
            }
        }

        // Times are absolute simulation minutes. A late plan retains its signed slack.
        public static (CargoFit.Verdict Fit, Outcome? Status, Plan Schedule) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Mechanism> mechanisms,
            IReadOnlyList<Bench> benches, long pickupMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (mechanisms == null || mechanisms.Count == 0 || benches == null || pickupMinute < 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Mechanism[mechanisms.Count];
            for (int i = 0; i < queue.Length; i++)
            {
                var job = mechanisms[i];
                if (!ValidId(job.Id) || !ids.Add(job.Id) || !ValidId(job.TypeId) ||
                    job.ArrivalMinute < 0 || job.RepairMinutes <= 0 ||
                    job.RepairMinutes > long.MaxValue - job.ArrivalMinute)
                    return (fit, Outcome.InvalidData, null);
                queue[i] = job;
            }

            ids.Clear();
            var free = new long[benches.Count];
            for (int i = 0; i < free.Length; i++)
            {
                var bench = benches[i];
                if (!ValidId(bench.Id) || !ids.Add(bench.Id) || !ValidId(bench.TypeId) ||
                    bench.FreeFromMinute < 0)
                    return (fit, Outcome.InvalidData, null);
                free[i] = bench.FreeFromMinute;
            }

            Array.Sort(queue, (a, b) => a.ArrivalMinute != b.ArrivalMinute
                ? a.ArrivalMinute.CompareTo(b.ArrivalMinute)
                : string.CompareOrdinal(a.Id, b.Id));

            var assignments = new Assignment[queue.Length];
            long last = 0;
            for (int i = 0; i < queue.Length; i++)
            {
                var job = queue[i];
                int best = -1;
                long start = 0;
                for (int j = 0; j < free.Length; j++)
                {
                    if (benches[j].TypeId != job.TypeId) continue;
                    long candidate = Math.Max(job.ArrivalMinute, free[j]);
                    if (best < 0 || candidate < start ||
                        (candidate == start && string.CompareOrdinal(benches[j].Id, benches[best].Id) < 0))
                    {
                        best = j;
                        start = candidate;
                    }
                }

                if (best < 0) return (fit, Outcome.NoCompatibleBench, null);
                if (job.RepairMinutes > long.MaxValue - start)
                    return (fit, Outcome.InvalidData, null);

                long end = start + job.RepairMinutes;
                free[best] = end;
                assignments[i] = new Assignment(job.Id, benches[best].Id, start, end);
                last = Math.Max(last, end);
            }

            return (fit, last <= pickupMinute ? Outcome.Ready : Outcome.Late,
                new Plan(assignments, last, pickupMinute));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
