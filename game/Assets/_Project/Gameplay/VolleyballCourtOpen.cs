using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VolleyballCourtOpen
    {
        public enum Outcome { Blocked, InvalidData, Incomplete, Ready }

        public readonly struct Item
        {
            public readonly string Category;
            public readonly long Units;

            public Item(string category, long units)
            {
                Category = category;
                Units = units;
            }
        }

        public readonly struct Court
        {
            public readonly string Id;
            public readonly Item[] Required;

            public Court(string id, params Item[] required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id, CourtId;
            public readonly long Minute;
            public readonly Item[] Items;

            public Receipt(string id, string courtId, long minute, params Item[] items)
            {
                Id = id;
                CourtId = courtId;
                Minute = minute;
                Items = items;
            }
        }

        public readonly struct Opening
        {
            public readonly string CourtId;
            public readonly long? Minute;
            public readonly IReadOnlyList<Item> Missing;

            internal Opening(string courtId, long? minute, List<Item> missing)
            {
                CourtId = courtId;
                Minute = minute;
                Missing = missing.AsReadOnly();
            }
        }

        private sealed class Progress
        {
            public readonly SortedDictionary<string, long> Remaining =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            public int Pending;
            public long? Minute;
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Receipts are chronological, with one line per category per receipt.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Opening> Courts) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Court> courts, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.Blocked, null);
            if (courts == null || courts.Count == 0 || receipts == null)
                return (fit, Outcome.InvalidData, null);

            var states = new SortedDictionary<string, Progress>(StringComparer.Ordinal);
            foreach (var court in courts)
            {
                if (!ValidId(court.Id) || states.ContainsKey(court.Id) ||
                    court.Required == null || court.Required.Length == 0)
                    return (fit, Outcome.InvalidData, null);

                var state = new Progress();
                foreach (var item in court.Required)
                {
                    if (!ValidId(item.Category) || item.Units <= 0 ||
                        state.Remaining.ContainsKey(item.Category))
                        return (fit, Outcome.InvalidData, null);
                    state.Remaining.Add(item.Category, item.Units);
                }
                state.Pending = state.Remaining.Count;
                states.Add(court.Id, state);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var categories = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                if (!ValidId(receipt.Id) || !ids.Add(receipt.Id) || receipt.Minute < previous ||
                    !ValidId(receipt.CourtId) || !states.TryGetValue(receipt.CourtId, out var state) ||
                    receipt.Items == null || receipt.Items.Length == 0)
                    return (fit, Outcome.InvalidData, null);

                previous = receipt.Minute;
                categories.Clear();
                foreach (var item in receipt.Items)
                {
                    if (!ValidId(item.Category) || !categories.Add(item.Category) || item.Units <= 0 ||
                        !state.Remaining.TryGetValue(item.Category, out long left))
                        return (fit, Outcome.InvalidData, null);

                    // Subtract only the outstanding units so surplus never overflows a total.
                    long after = left - Math.Min(left, item.Units);
                    state.Remaining[item.Category] = after;
                    if (left > 0 && after == 0) state.Pending--;
                }
                if (state.Pending == 0 && !state.Minute.HasValue) state.Minute = receipt.Minute;
            }

            var result = new List<Opening>(states.Count);
            var status = Outcome.Ready;
            foreach (var pair in states)
            {
                var missing = new List<Item>();
                foreach (var line in pair.Value.Remaining)
                    if (line.Value > 0) missing.Add(new Item(line.Key, line.Value));
                if (missing.Count > 0) status = Outcome.Incomplete;
                result.Add(new Opening(pair.Key, pair.Value.Minute, missing));
            }
            return (fit, status, result.AsReadOnly());
        }
    }
}
