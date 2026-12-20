using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashCourtRelease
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

        public readonly struct Court
        {
            public readonly string Id;
            public readonly IReadOnlyList<Item> Required;

            public Court(string id, params Item[] required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string CourtId;
            public readonly long Minute;
            public readonly IReadOnlyList<Item> Items;

            public Receipt(string id, string courtId, long minute, params Item[] items)
            {
                Id = id;
                CourtId = courtId;
                Minute = minute;
                Items = items;
            }
        }

        public readonly struct Release
        {
            public readonly string CourtId;
            public readonly long? ReadyMinute;
            public readonly IReadOnlyList<string> Missing;

            internal Release(string courtId, long? readyMinute, List<string> missing)
            {
                CourtId = courtId;
                ReadyMinute = readyMinute;
                Missing = missing.AsReadOnly();
            }
        }

        private sealed class Progress
        {
            public readonly SortedDictionary<string, long> Remaining =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            public long? ReadyMinute;
            public int OpenCategories;
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed ID.");
        }

        private static void ValidateItems(IReadOnlyList<Item> items)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("Expected at least one category.");

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                ValidateId(item.CategoryId);
                if (item.Units <= 0 || !seen.Add(item.CategoryId))
                    throw new ArgumentException("Expected positive units and unique categories.");
            }
        }

        // Invalid scenarios throw ArgumentException. A valid unfinished court has no ready minute.
        public static (CargoFit.Verdict Status, IReadOnlyList<Release> Courts) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Court> courts, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (courts == null || courts.Count == 0 || receipts == null)
                throw new ArgumentException("Expected courts and a receipt sequence.");

            var states = new SortedDictionary<string, Progress>(StringComparer.Ordinal);
            foreach (var court in courts)
            {
                ValidateId(court.Id);
                ValidateItems(court.Required);
                var state = new Progress { OpenCategories = court.Required.Count };
                foreach (var item in court.Required)
                    state.Remaining.Add(item.CategoryId, item.Units);
                states.Add(court.Id, state);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                ValidateId(receipt.Id);
                ValidateId(receipt.CourtId);
                if (!ids.Add(receipt.Id) || receipt.Minute < previous ||
                    !states.TryGetValue(receipt.CourtId, out var state))
                    throw new ArgumentException("Duplicate receipt, invalid chronology or unknown court.");

                previous = receipt.Minute;
                ValidateItems(receipt.Items);
                foreach (var item in receipt.Items)
                {
                    if (!state.Remaining.TryGetValue(item.CategoryId, out long need))
                        throw new ArgumentException("Category outside court requirements.");

                    // Track only deficits so even repeated surplus cannot overflow a total.
                    if (need == 0) continue;
                    long left = need > item.Units ? need - item.Units : 0;
                    state.Remaining[item.CategoryId] = left;
                    if (left == 0) state.OpenCategories--;
                }
                if (state.OpenCategories == 0 && !state.ReadyMinute.HasValue)
                    state.ReadyMinute = receipt.Minute;
            }

            var results = new List<Release>(states.Count);
            foreach (var pair in states)
            {
                var missing = new List<string>();
                foreach (var category in pair.Value.Remaining)
                    if (category.Value > 0) missing.Add(category.Key);
                results.Add(new Release(pair.Key, pair.Value.ReadyMinute, missing));
            }
            return (fit.Status, results.AsReadOnly());
        }
    }
}
