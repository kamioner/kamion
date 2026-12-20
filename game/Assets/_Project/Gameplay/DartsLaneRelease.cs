using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsLaneRelease
    {
        public enum Status { Blocked, InvalidData, Incomplete, Ready }

        public readonly struct Item
        {
            public readonly string CategoryId;
            public readonly long Quantity;

            public Item(string categoryId, long quantity)
            {
                CategoryId = categoryId;
                Quantity = quantity;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string LaneId;
            public readonly long Minute;
            public readonly IReadOnlyList<Item> Items;

            public Receipt(string id, string laneId, long minute, IReadOnlyList<Item> items)
            {
                Id = id;
                LaneId = laneId;
                Minute = minute;
                Items = items;
            }
        }

        private sealed class Lane
        {
            public readonly SortedDictionary<string, long> Missing =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            public readonly Dictionary<string, long> Received =
                new Dictionary<string, long>(StringComparer.Ordinal);
            public long? ReadyMinute;

            public bool Accept(Item item)
            {
                if (!Valid(item) || !Received.TryGetValue(item.CategoryId, out long total) ||
                    total > long.MaxValue - item.Quantity)
                    return false;

                Received[item.CategoryId] = total + item.Quantity;
                if (Missing.TryGetValue(item.CategoryId, out long remaining))
                {
                    if (item.Quantity >= remaining)
                        Missing.Remove(item.CategoryId);
                    else
                        Missing[item.CategoryId] = remaining - item.Quantity;
                }
                return true;
            }
        }

        public readonly struct Release
        {
            public readonly string LaneId;
            public readonly long? ReadyMinute;
            public readonly IReadOnlyList<Item> Missing;

            internal Release(string laneId, long? readyMinute, IReadOnlyList<Item> missing)
            {
                LaneId = laneId;
                ReadyMinute = readyMinute;
                Missing = missing;
            }
        }

        private static bool Valid(Item item) =>
            !string.IsNullOrWhiteSpace(item.CategoryId) && item.Quantity > 0;

        // Receipts are lane-specific and chronological. Equal minutes retain input order.
        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Release> Lanes) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string LaneId, IReadOnlyList<Item> Requirements)> lanes,
            IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            var invalid = (fit, Status.InvalidData, (IReadOnlyList<Release>)null);
            if (lanes == null || lanes.Count == 0 || receipts == null)
                return invalid;

            var states = new SortedDictionary<string, Lane>(StringComparer.Ordinal);
            foreach (var (id, requirements) in lanes)
            {
                if (string.IsNullOrWhiteSpace(id) || states.ContainsKey(id) ||
                    requirements == null || requirements.Count == 0)
                    return invalid;

                var lane = new Lane();
                foreach (var item in requirements)
                {
                    if (!Valid(item) || lane.Missing.ContainsKey(item.CategoryId))
                        return invalid;
                    lane.Missing.Add(item.CategoryId, item.Quantity);
                    lane.Received.Add(item.CategoryId, 0);
                }
                states.Add(id, lane);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                if (string.IsNullOrWhiteSpace(receipt.Id) || !ids.Add(receipt.Id) ||
                    receipt.LaneId == null || !states.TryGetValue(receipt.LaneId, out var lane) ||
                    receipt.Minute < previous || receipt.Items == null || receipt.Items.Count == 0)
                    return invalid;

                previous = receipt.Minute;
                foreach (var item in receipt.Items)
                    if (!lane.Accept(item))
                        return invalid;

                if (lane.Missing.Count == 0 && !lane.ReadyMinute.HasValue)
                    lane.ReadyMinute = receipt.Minute;
            }

            var result = new List<Release>();
            var status = Status.Ready;
            foreach (var entry in states)
            {
                var missing = new List<Item>();
                foreach (var pair in entry.Value.Missing)
                    missing.Add(new Item(pair.Key, pair.Value));
                if (missing.Count > 0)
                    status = Status.Incomplete;
                result.Add(new Release(entry.Key, entry.Value.ReadyMinute, missing.AsReadOnly()));
            }
            return (fit, status, result.AsReadOnly());
        }
    }
}
