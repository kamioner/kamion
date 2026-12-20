using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingRackPick
    {
        public readonly struct Rack
        {
            public readonly string Id;
            public readonly int Capacity;
            public readonly bool Available;

            public Rack(string id, int capacity, bool available = true)
            {
                Id = id;
                Capacity = capacity;
                Available = available;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Selected }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<string> RackIds { get; }
            public long EmptySlots { get; }

            internal Result(Outcome status, string[] ids, long emptySlots)
            {
                Status = status;
                RackIds = Array.AsReadOnly(ids);
                EmptySlots = emptySlots;
            }
        }

        private sealed class Choice
        {
            public readonly string Id;
            public readonly Choice Next;
            public readonly int Count;

            public Choice(string id, Choice next)
            {
                Id = id;
                Next = next;
                Count = (next?.Count ?? 0) + 1;
            }
        }

        // Operation is null unless the pallet declaration is compatible.
        public static (CargoFit.Verdict Verdict, Result Operation) Pick(
            CargoFit.Feature? declared, int trays, IReadOnlyList<Rack> racks)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            Result Invalid() => new Result(Outcome.InvalidData, Array.Empty<string>(), 0);
            if (trays < 0 || racks == null) return (verdict, Invalid());

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var available = new List<Rack>();
            // Both the input count and each capacity are bounded by Int32.MaxValue.
            long total = 0;
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || !ids.Add(rack.Id) || rack.Capacity <= 0)
                    return (verdict, Invalid());
                if (!rack.Available) continue;
                available.Add(rack);
                total += rack.Capacity;
            }

            if (total < trays)
                return (verdict, new Result(Outcome.Infeasible, Array.Empty<string>(), 0));
            if (trays == 0)
                return (verdict, new Result(Outcome.Selected, Array.Empty<string>(), 0));

            available.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            var partial = new Dictionary<long, Choice> { [0] = null };
            Choice best = null;
            long bestSum = 0;
            foreach (var rack in available)
            {
                // Snapshot prevents reusing this rack. For equal sum and count the
                // new list wins: its first ID precedes every previously processed ID.
                foreach (var entry in new List<KeyValuePair<long, Choice>>(partial))
                {
                    int count = (entry.Value?.Count ?? 0) + 1;
                    long sum = entry.Key + rack.Capacity;
                    if (sum >= trays)
                    {
                        if (best == null || count < best.Count || (count == best.Count && sum <= bestSum))
                        {
                            best = new Choice(rack.Id, entry.Value);
                            bestSum = sum;
                        }
                    }
                    else if ((best == null || count < best.Count) &&
                             (!partial.TryGetValue(sum, out var old) || count <= old.Count))
                    {
                        partial[sum] = new Choice(rack.Id, entry.Value);
                    }
                }
            }

            var selected = new string[best.Count];
            for (var node = best; node != null; node = node.Next)
                selected[selected.Length - node.Count] = node.Id;
            return (verdict, new Result(Outcome.Selected, selected, bestSum - trays));
        }
    }
}
