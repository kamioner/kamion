using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaBuoyCrate
    {
        public readonly struct Buoy
        {
            public readonly string Id, ColorId;
            public readonly long MassG;

            public Buoy(string id, string colorId, long massG)
            {
                Id = id;
                ColorId = colorId;
                MassG = massG;
            }
        }

        public sealed class Crate
        {
            public string ColorId { get; }
            public IReadOnlyList<string> BuoyIds { get; }
            public long NetG { get; }
            public long GrossG { get; }

            internal Crate(string color, List<string> ids, long net, long tare)
            {
                ColorId = color;
                BuoyIds = ids.AsReadOnly();
                NetG = net;
                GrossG = checked(net + tare);
            }
        }

        public enum Status { Blocked, Invalid, Infeasible, Packed }

        public sealed class Plan
        {
            public IReadOnlyList<Crate> Crates { get; }
            public int Count => Crates.Count;
            public long NetG { get; }
            public long GrossG { get; }

            internal Plan(List<Crate> crates, long net, long tare)
            {
                Crates = crates.AsReadOnly();
                NetG = net;
                GrossG = checked(net + tare * Count);
            }
        }

        public static (CargoFit.Verdict Fit, Status State, Plan Result) Pack(
            CargoFit.Feature? declared, IReadOnlyList<Buoy> buoys, int slots, long tareG, long maxGrossG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Status.Blocked, null);
            if (buoys == null || slots <= 0 || tareG < 0 || maxGrossG <= 0)
                return (fit, Status.Invalid, null);

            long capacity = maxGrossG - tareG;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new SortedDictionary<string, List<Buoy>>(StringComparer.Ordinal);
            long total = 0;
            bool tooHeavy = false;
            foreach (var b in buoys)
            {
                if (string.IsNullOrWhiteSpace(b.Id) || string.IsNullOrWhiteSpace(b.ColorId) ||
                    !ids.Add(b.Id) || b.MassG <= 0 || b.MassG > long.MaxValue - total)
                    return (fit, Status.Invalid, null);

                total += b.MassG;
                tooHeavy |= b.MassG > capacity;
                if (!groups.TryGetValue(b.ColorId, out var group))
                    groups.Add(b.ColorId, group = new List<Buoy>());
                group.Add(b);
            }
            if (tooHeavy) return (fit, Status.Infeasible, null);

            var crates = new List<Crate>();
            foreach (var group in groups.Values)
                PackColor(group, slots, capacity, tareG, crates);
            if (crates.Count > 0 && tareG > (long.MaxValue - total) / crates.Count)
                return (fit, Status.Invalid, null);
            return (fit, Status.Packed, new Plan(crates, total, tareG));
        }

        private static void PackColor(List<Buoy> items, int slots, long capacity, long tare,
            List<Crate> output)
        {
            items.Sort((a, b) => a.MassG != b.MassG
                ? b.MassG.CompareTo(a.MassG) : string.CompareOrdinal(a.Id, b.Id));
            long mass = 0;
            int heavy = 0;
            foreach (var item in items)
            {
                mass += item.MassG;
                if (item.MassG > capacity / 2) heavy++;
            }

            // Each heavy buoy needs its own crate. The lightest buoy bounds usable slots.
            slots = (int)Math.Min(slots, capacity / items[items.Count - 1].MassG);
            int lower = Math.Max(1 + (items.Count - 1) / slots, (int)(1 + (mass - 1) / capacity));
            var assignment = new int[items.Count];
            int count = Math.Max(heavy, lower);
            while (!TryAssign(items, slots, capacity, count, assignment)) count++;

            var ids = new List<string>[count];
            var net = new long[count];
            for (int i = 0; i < items.Count; i++)
            {
                int bin = assignment[i];
                if (ids[bin] == null) ids[bin] = new List<string>();
                ids[bin].Add(items[i].Id);
                net[bin] += items[i].MassG;
            }
            for (int i = 0; i < count; i++)
                output.Add(new Crate(items[0].ColorId, ids[i], net[i], tare));
        }

        // Iterative backtracking keeps large shipments off the call stack.
        private static bool TryAssign(List<Buoy> items, int slots, long capacity, int count,
            int[] assignment)
        {
            var used = new int[count];
            var mass = new long[count];
            int index = 0, start = 0, firstFree = 0;
            while (index < items.Count)
            {
                long weight = items[index].MassG;
                int bin = Math.Max(start, firstFree);
                while (bin < count && (used[bin] == slots || mass[bin] > capacity - weight))
                    bin++;
                if (bin < count)
                {
                    assignment[index++] = bin;
                    used[bin]++;
                    mass[bin] += weight;
                    while (firstFree < count && (used[firstFree] == slots || mass[firstFree] == capacity))
                        firstFree++;
                    start = 0;
                    continue;
                }

                if (index == 0) return false;
                int previous = assignment[--index];
                firstFree = Math.Min(firstFree, previous);
                used[previous]--;
                mass[previous] -= items[index].MassG;
                // Empty crates are interchangeable, as are equal adjacent loads.
                start = used[previous] == 0 ? count : previous + 1;
                while (start < count && used[start] == used[previous] && mass[start] == mass[previous])
                    start++;
            }
            return true;
        }
    }
}
