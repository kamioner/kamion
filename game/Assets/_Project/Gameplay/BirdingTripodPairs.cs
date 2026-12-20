using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingTripodPairs
    {
        public enum Kind { Tripod, BallHead, FluidHead }

        public readonly struct Item
        {
            public readonly string Id;
            public readonly Kind Type;
            public readonly decimal ThreadMm;
            public readonly int CapacityG;

            public Item(string id, Kind type, decimal threadMm, int capacityG)
            {
                Id = id;
                Type = type;
                ThreadMm = threadMm;
                CapacityG = capacityG;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string TripodId, string HeadId)> Pairs { get; }
            public int CompleteSets => Pairs.Count;
            public IReadOnlyList<string> SpareTripods { get; }
            public IReadOnlyList<string> SpareBallHeads { get; }
            public IReadOnlyList<string> SpareFluidHeads { get; }

            internal Result(List<(string, string)> pairs, List<string> tripods,
                List<string> balls, List<string> fluids)
            {
                Pairs = pairs.AsReadOnly();
                SpareTripods = tripods.AsReadOnly();
                SpareBallHeads = balls.AsReadOnly();
                SpareFluidHeads = fluids.AsReadOnly();
            }
        }

        // Invalid inventory throws. A valid inventory without matches returns all items as spares.
        public static (CargoFit.Verdict Status, Result Inventory) Match(
            CargoFit.Feature? declared, IReadOnlyList<Item> items)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);
            if (items == null) throw new ArgumentNullException(nameof(items));

            var ordered = new List<Item>(items);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in ordered)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Expected unique, nonblank item IDs.", nameof(items));
                if (item.ThreadMm <= 0 || item.CapacityG <= 0 ||
                    item.Type < Kind.Tripod || item.Type > Kind.FluidHead)
                    throw new ArgumentOutOfRangeException(nameof(items), item.Id, "Invalid item specification.");
            }
            ordered.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            // Within a class every head fits every tripod. Each queue yields min(heads, tripods)
            // pairs, so all counts are bounded by the input list size.
            var heads = new Dictionary<(decimal, int), Queue<Item>>();
            foreach (var item in ordered)
            {
                if (item.Type == Kind.Tripod) continue;
                var key = (item.ThreadMm, item.CapacityG);
                if (!heads.TryGetValue(key, out var queue))
                    heads.Add(key, queue = new Queue<Item>());
                queue.Enqueue(item);
            }

            var pairs = new List<(string, string)>();
            var tripods = new List<string>();
            var balls = new List<string>();
            var fluids = new List<string>();
            foreach (var item in ordered)
            {
                if (item.Type != Kind.Tripod) continue;
                if (heads.TryGetValue((item.ThreadMm, item.CapacityG), out var queue) && queue.Count > 0)
                    pairs.Add((item.Id, queue.Dequeue().Id));
                else
                    tripods.Add(item.Id);
            }
            foreach (var queue in heads.Values)
                foreach (var head in queue)
                    (head.Type == Kind.BallHead ? balls : fluids).Add(head.Id);
            balls.Sort(StringComparer.Ordinal);
            fluids.Sort(StringComparer.Ordinal);
            return (fit.Status, new Result(pairs, tripods, balls, fluids));
        }
    }
}
