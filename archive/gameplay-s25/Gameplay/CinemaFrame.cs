using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaFrame
    {
        public readonly struct Segment
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly int Stock;

            public Segment(string id, int lengthMm, int stock = 1)
            {
                Id = id;
                LengthMm = lengthMm;
                Stock = stock;
            }
        }

        public enum Outcome { InvalidData, Impossible, Assembled }

        // Runs in ordinal order represent the sorted ID list without expanding stock.
        public sealed class Plan
        {
            public string Id { get; }
            public int Quantity { get; }
            public int Count { get; }
            public Plan Next { get; }

            internal Plan(string id, int quantity, Plan tail)
            {
                Id = id;
                Count = checked(quantity + (tail?.Count ?? 0));
                Quantity = tail?.Id == id ? checked(quantity + tail.Quantity) : quantity;
                Next = tail?.Id == id ? tail.Next : tail;
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome? Status, Plan Selection) Solve(
            int targetMm, IReadOnlyList<Segment> inventory, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);
            if (targetMm <= 0 || inventory == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var usable = new List<Segment>();
            long capacity = 0;
            foreach (var item in inventory)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() ||
                    !ids.Add(item.Id) || item.LengthMm <= 0 || item.Stock < 0)
                    return (verdict, Outcome.InvalidData, null);

                int limit = Math.Min(item.Stock, targetMm / item.LengthMm);
                if (limit == 0) continue;
                usable.Add(new Segment(item.Id, item.LengthMm, limit));
                capacity += (long)limit * item.LengthMm;
            }

            if (capacity < targetMm)
                return (verdict, Outcome.Impossible, null);

            usable.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            var best = new Dictionary<int, Plan> { [0] = null };
            foreach (var item in usable)
            {
                // Binary bundles span every quantity from zero to the capped stock.
                // Largest first lets the remaining capacity prune unreachable sums.
                for (int left = item.Stock; left > 0; left /= 2)
                {
                    int take = left - left / 2;
                    int length = checked(take * item.LengthMm);
                    capacity -= length;
                    var next = new Dictionary<int, Plan>();
                    foreach (var state in best)
                    {
                        int gap = targetMm - state.Key;
                        if (gap <= capacity)
                            KeepBest(next, state.Key, state.Value);
                        if (gap >= length && gap - length <= capacity)
                            KeepBest(next, state.Key + length, new Plan(item.Id, take, state.Value));
                    }
                    best = next;
                }
            }

            return best.TryGetValue(targetMm, out var selection)
                ? (verdict, Outcome.Assembled, selection)
                : (verdict, Outcome.Impossible, null);
        }

        private static void KeepBest(Dictionary<int, Plan> best, int sum, Plan candidate)
        {
            if (!best.TryGetValue(sum, out var current) || candidate.Count < current.Count ||
                (candidate.Count == current.Count && Earlier(candidate, current)))
                best[sum] = candidate;
        }

        private static bool Earlier(Plan a, Plan b)
        {
            while (a != null)
            {
                int order = string.CompareOrdinal(a.Id, b.Id);
                if (order != 0) return order < 0;
                // More copies of the smaller ID precede the next, larger ID.
                if (a.Quantity != b.Quantity) return a.Quantity > b.Quantity;
                a = a.Next;
                b = b.Next;
            }
            return false;
        }
    }
}
