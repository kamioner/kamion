using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeBenchQueue
    {
        public readonly struct Bench
        {
            public readonly string Id;
            public readonly long OpenMinute, CloseMinute, MaxLengthMm, MaxMassG;

            public Bench(string id, long openMinute, long closeMinute, long maxLengthMm, long maxMassG)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                MaxLengthMm = maxLengthMm;
                MaxMassG = maxMassG;
            }
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long ArrivalMinute, ServiceMinutes, LengthMm, MassG;

            public Crate(string id, long arrivalMinute, long serviceMinutes, long lengthMm, long massG)
            {
                Id = id;
                ArrivalMinute = arrivalMinute;
                ServiceMinutes = serviceMinutes;
                LengthMm = lengthMm;
                MassG = massG;
            }
        }

        public readonly struct Entry
        {
            public readonly Crate Crate;
            // Null bench and times mean no feasible slot.
            public readonly string BenchId;
            public readonly long? StartMinute, EndMinute;
            public long? WaitMinutes => StartMinute - Crate.ArrivalMinute;

            internal Entry(Crate crate, string benchId, long? start)
            {
                Crate = crate;
                BenchId = benchId;
                StartMinute = start;
                EndMinute = checked(start + crate.ServiceMinutes);
            }
        }

        public sealed class Schedule
        {
            public IReadOnlyList<Entry> Entries { get; }
            public int UnservedCount { get; }

            internal Schedule(Entry[] entries, int unserved)
            {
                Entries = Array.AsReadOnly(entries);
                UnservedCount = unserved;
            }
        }

        // Invalid definitions throw ArgumentException. A valid but infeasible
        // crate retains its position in arrival order and reserves no time.
        public static (CargoFit.Verdict Status, Schedule Result) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Bench> benches, IReadOnlyList<Crate> crates)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (benches == null) throw new ArgumentNullException(nameof(benches));
            if (crates == null) throw new ArgumentNullException(nameof(crates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var free = new long[benches.Count];
            for (int i = 0; i < free.Length; i++)
            {
                var b = benches[i];
                if (!ValidId(b.Id) || !ids.Add(b.Id) || b.OpenMinute < 0 ||
                    b.CloseMinute <= b.OpenMinute || b.MaxLengthMm <= 0 || b.MaxMassG <= 0)
                    throw new ArgumentException($"Invalid bench at index {i}.", nameof(benches));
                free[i] = b.OpenMinute;
            }

            ids.Clear();
            var arrivals = new Crate[crates.Count];
            for (int i = 0; i < arrivals.Length; i++)
            {
                var c = crates[i];
                if (!ValidId(c.Id) || !ids.Add(c.Id) || c.ArrivalMinute < 0 ||
                    c.ServiceMinutes <= 0 || c.LengthMm <= 0 || c.MassG <= 0)
                    throw new ArgumentException($"Invalid crate at index {i}.", nameof(crates));
                arrivals[i] = c;
            }
            Array.Sort(arrivals, (x, y) => x.ArrivalMinute != y.ArrivalMinute
                ? x.ArrivalMinute.CompareTo(y.ArrivalMinute) : string.CompareOrdinal(x.Id, y.Id));

            var entries = new Entry[arrivals.Length];
            int unserved = 0;
            for (int i = 0; i < arrivals.Length; i++)
            {
                var c = arrivals[i];
                int best = -1;
                long start = 0;
                for (int j = 0; j < free.Length; j++)
                {
                    var b = benches[j];
                    if (c.LengthMm > b.MaxLengthMm || c.MassG > b.MaxMassG) continue;
                    long candidate = Math.Max(c.ArrivalMinute, free[j]);
                    // Compare remaining time before adding, even near long.MaxValue.
                    if (c.ServiceMinutes > b.CloseMinute - candidate) continue;
                    if (best < 0 || candidate < start ||
                        (candidate == start && string.CompareOrdinal(b.Id, benches[best].Id) < 0))
                    {
                        best = j;
                        start = candidate;
                    }
                }

                if (best < 0)
                {
                    entries[i] = new Entry(c, null, null);
                    unserved++;
                    continue;
                }

                entries[i] = new Entry(c, benches[best].Id, start);
                free[best] = entries[i].EndMinute.Value;
            }
            return (status, new Schedule(entries, unserved));
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
