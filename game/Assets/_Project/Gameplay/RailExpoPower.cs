using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoPower
    {
        public enum Status { Blocked, Invalid, Impossible, Success }

        public sealed class Plan
        {
            public IReadOnlyList<string> First { get; }
            public IReadOnlyList<string> Second { get; }
            public int FirstReserveW { get; }
            public int SecondReserveW { get; }
            public int DifferenceW { get; }

            internal Plan(List<string> first, List<string> second, int reserve1, int reserve2, int difference)
            {
                First = first.AsReadOnly();
                Second = second.AsReadOnly();
                FirstReserveW = reserve1;
                SecondReserveW = reserve2;
                DifferenceW = difference;
            }
        }

        public static (CargoFit.Verdict Verdict, Status State, Plan Result) Split(
            CargoFit.Feature? declared, IReadOnlyList<(string Id, int Watts)> sections,
            int firstLimitW, int secondLimitW)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Status.Blocked, null);
            if (sections == null || firstLimitW < 0 || secondLimitW < 0)
                return (verdict, Status.Invalid, null);

            var sorted = new SortedDictionary<string, int>(StringComparer.Ordinal);
            long total = 0;
            foreach (var section in sections)
            {
                if (string.IsNullOrWhiteSpace(section.Id) || section.Watts <= 0 ||
                    sorted.ContainsKey(section.Id))
                    return (verdict, Status.Invalid, null);
                sorted.Add(section.Id, section.Watts);
                total += section.Watts;
            }
            if (total > (long)firstLimitW + secondLimitW)
                return (verdict, Status.Impossible, null);

            var ids = new List<string>(sorted.Keys);
            var states = new Dictionary<int, Node> { [0] = null };
            long processed = 0;
            // Descending IDs: prepending this ID beats every nonempty suffix
            // for the same sum. Positive watts exclude a tie with the empty list.
            for (int i = ids.Count - 1; i >= 0; --i)
            {
                int watts = sorted[ids[i]];
                processed += watts;
                var next = new Dictionary<int, Node>();
                foreach (var entry in states)
                    if (processed - entry.Key <= secondLimitW)
                        next.Add(entry.Key, entry.Value);
                foreach (var entry in states)
                    if (entry.Key <= firstLimitW - watts)
                        next[entry.Key + watts] = new Node(ids[i], entry.Value);
                if (next.Count == 0) return (verdict, Status.Impossible, null);
                states = next;
            }

            long difference = long.MaxValue;
            int load = 0;
            Node best = null;
            foreach (var entry in states)
            {
                long gap = Math.Abs(total - 2L * entry.Key);
                if (gap < difference || (gap == difference && Earlier(entry.Value, best)))
                {
                    difference = gap;
                    load = entry.Key;
                    best = entry.Value;
                }
            }

            var first = new List<string>();
            var second = new List<string>();
            foreach (string id in ids)
            {
                if (best != null && id == best.Id)
                {
                    first.Add(id);
                    best = best.Next;
                }
                else second.Add(id);
            }
            return (verdict, Status.Success, new Plan(first, second, firstLimitW - load,
                secondLimitW - checked((int)(total - load)), checked((int)difference)));
        }

        private sealed class Node
        {
            internal readonly string Id;
            internal readonly Node Next;
            internal Node(string id, Node next) { Id = id; Next = next; }
        }

        private static bool Earlier(Node a, Node b)
        {
            while (a != null && b != null)
            {
                int comparison = string.CompareOrdinal(a.Id, b.Id);
                if (comparison != 0) return comparison < 0;
                a = a.Next;
                b = b.Next;
            }
            return a == null && b != null;
        }
    }
}
