using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingTowerRelease
    {
        public readonly struct Item
        {
            public readonly string CategoryId;
            public readonly long Units;

            public Item(string categoryId, long units)
            {
                CategoryId = categoryId;
                Units = units;
            }
        }

        public readonly struct Tower
        {
            public readonly string Id;
            public readonly IReadOnlyList<Item> Required;

            public Tower(string id, IReadOnlyList<Item> required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string TowerId;
            public readonly long Minute;
            public readonly IReadOnlyList<Item> Items;

            public Receipt(string id, string towerId, long minute, IReadOnlyList<Item> items)
            {
                Id = id;
                TowerId = towerId;
                Minute = minute;
                Items = items;
            }
        }

        public readonly struct Release
        {
            public readonly string TowerId;
            public readonly long? ReadyMinute;
            public readonly IReadOnlyList<Item> Missing;

            internal Release(string towerId, long? readyMinute, List<Item> missing)
            {
                TowerId = towerId;
                ReadyMinute = readyMinute;
                Missing = missing.AsReadOnly();
            }
        }

        private sealed class Progress
        {
            public readonly SortedDictionary<string, long> Remaining =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            public int OpenCategories;
            public long? ReadyMinute;
        }

        // Invalid scenarios throw ArgumentException. A valid but incomplete tower has no ready minute.
        public static (CargoFit.Verdict Status, IReadOnlyList<Release> Towers) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Tower> towers, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (towers == null || towers.Count == 0 || receipts == null)
                throw new ArgumentException("Expected towers and a receipt history.");

            var states = new SortedDictionary<string, Progress>(StringComparer.Ordinal);
            foreach (var tower in towers)
            {
                CheckId(tower.Id);
                var state = new Progress();
                states.Add(tower.Id, state);
                CheckItems(tower.Required);
                foreach (var item in tower.Required)
                    state.Remaining.Add(item.CategoryId, item.Units);
                state.OpenCategories = state.Remaining.Count;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                CheckId(receipt.Id);
                CheckId(receipt.TowerId);
                if (!seen.Add(receipt.Id) || receipt.Minute < previous ||
                    !states.TryGetValue(receipt.TowerId, out var state))
                    throw new ArgumentException("Duplicate, out-of-order or unassigned receipt.");
                previous = receipt.Minute;
                CheckItems(receipt.Items);
                foreach (var item in receipt.Items)
                {
                    if (!state.Remaining.TryGetValue(item.CategoryId, out long need))
                        throw new ArgumentException("Category outside tower requirements.");
                    if (need == 0) continue;

                    // Subtract only outstanding units so surplus never overflows a running total.
                    long left = need - Math.Min(need, item.Units);
                    state.Remaining[item.CategoryId] = left;
                    if (left == 0) state.OpenCategories--;
                }
                if (state.OpenCategories == 0 && !state.ReadyMinute.HasValue)
                    state.ReadyMinute = receipt.Minute;
            }

            var result = new List<Release>(states.Count);
            foreach (var pair in states)
            {
                var missing = new List<Item>();
                foreach (var entry in pair.Value.Remaining)
                    if (entry.Value > 0) missing.Add(new Item(entry.Key, entry.Value));
                result.Add(new Release(pair.Key, pair.Value.ReadyMinute, missing));
            }
            return (fit.Status, result.AsReadOnly());
        }

        private static void CheckId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed ID.");
        }

        private static void CheckItems(IReadOnlyList<Item> items)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("Expected equipment.");
            var categories = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                CheckId(item.CategoryId);
                if (item.Units <= 0 || !categories.Add(item.CategoryId))
                    throw new ArgumentException("Expected unique categories with positive quantities.");
            }
        }
    }
}
