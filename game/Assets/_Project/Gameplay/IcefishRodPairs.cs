using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishRodPairs
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly string MountId;
            public readonly int LengthClassMm;

            public Item(string id, string mountId, int lengthClassMm)
            {
                Id = id;
                MountId = mountId;
                LengthClassMm = lengthClassMm;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string RodId, string ReelId)> Pairs { get; }
            public int MaximumSets => Pairs.Count;
            public bool CanMakeSet => MaximumSets > 0;
            public IReadOnlyList<Item> UnpairedRods { get; }
            public IReadOnlyList<Item> UnpairedReels { get; }

            internal Result(List<(string, string)> pairs, List<Item> rods, List<Item> reels)
            {
                Pairs = pairs.AsReadOnly();
                UnpairedRods = rods.AsReadOnly();
                UnpairedReels = reels.AsReadOnly();
            }
        }

        // Each physical item has a unique ID across both inventories.
        public static (CargoFit.Verdict Status, Result Value) Match(
            CargoFit.Feature? declared, IReadOnlyList<Item> rods, IReadOnlyList<Item> reels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sortedRods = ValidateAndSort(rods, ids, nameof(rods));
            var sortedReels = ValidateAndSort(reels, ids, nameof(reels));
            var available = new Dictionary<(string, int), Queue<Item>>();
            foreach (var reel in sortedReels)
            {
                var key = (reel.MountId, reel.LengthClassMm);
                if (!available.TryGetValue(key, out var queue))
                    available.Add(key, queue = new Queue<Item>());
                queue.Enqueue(reel);
            }

            // Classes are disjoint. Exhausting either side reaches the maximum
            // in each class. Pair count is bounded by both input counts.
            var pairs = new List<(string, string)>();
            var remainingRods = new List<Item>();
            foreach (var rod in sortedRods)
            {
                if (available.TryGetValue((rod.MountId, rod.LengthClassMm), out var queue)
                    && queue.Count > 0)
                    pairs.Add((rod.Id, queue.Dequeue().Id));
                else
                    remainingRods.Add(rod);
            }

            var remainingReels = new List<Item>();
            foreach (var queue in available.Values)
                remainingReels.AddRange(queue);
            remainingReels.Sort(CompareIds);
            return (fit.Status, new Result(pairs, remainingRods, remainingReels));
        }

        private static int CompareIds(Item a, Item b) => string.CompareOrdinal(a.Id, b.Id);

        private static List<Item> ValidateAndSort(IReadOnlyList<Item> items,
            HashSet<string> ids, string parameter)
        {
            if (items == null)
                throw new ArgumentNullException(parameter);

            var copy = new List<Item>(items.Count);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() ||
                    string.IsNullOrWhiteSpace(item.MountId) || item.MountId != item.MountId.Trim())
                    throw new ArgumentException("Expected nonblank, trimmed IDs.", parameter);
                if (!ids.Add(item.Id))
                    throw new ArgumentException("Duplicate equipment ID.", parameter);
                if (item.LengthClassMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Length class must be positive.");
                copy.Add(item);
            }
            copy.Sort(CompareIds);
            return copy;
        }
    }
}
