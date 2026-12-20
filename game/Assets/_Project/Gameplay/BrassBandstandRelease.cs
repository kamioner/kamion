using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassBandstandRelease
    {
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

        public sealed class Stand
        {
            public string Id;
            public IReadOnlyList<Item> Required;
        }

        public sealed class Receipt
        {
            public string Id;
            public string StandId;
            public long Minute;
            public IReadOnlyList<Item> Items;
        }

        public sealed class Release
        {
            public string StandId { get; }
            public long? FirstMinute { get; }
            public IReadOnlyList<Item> Missing { get; }

            internal Release(string id, long? minute, List<Item> missing)
            {
                StandId = id;
                FirstMinute = minute;
                Missing = missing.AsReadOnly();
            }
        }

        private sealed class Progress
        {
            public readonly SortedDictionary<string, long> Required =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            public readonly Dictionary<string, long> Received =
                new Dictionary<string, long>(StringComparer.Ordinal);
            public int Completed;
            public long? FirstMinute;
        }

        private static string ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed identifier.");
            return id;
        }

        // Invalid scenarios throw ArgumentException, unrepresentable totals throw
        // OverflowException. A valid shortage leaves FirstMinute null on that stand.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Release> Releases) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Stand> stands, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stands == null || stands.Count == 0 || receipts == null)
                throw new ArgumentException("Expected stands and a receipt log.");

            var states = new SortedDictionary<string, Progress>(StringComparer.Ordinal);
            foreach (var stand in stands)
            {
                if (stand?.Required == null || stand.Required.Count == 0)
                    throw new ArgumentException("A stand needs equipment requirements.");

                var state = new Progress();
                states.Add(ValidId(stand.Id), state);
                foreach (var item in stand.Required)
                {
                    if (item.Units <= 0)
                        throw new ArgumentException("Required units must be positive.");
                    state.Required.Add(ValidId(item.Category), item.Units);
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                if (receipt?.Items == null || receipt.Items.Count == 0 ||
                    receipt.Minute < previous || !seen.Add(ValidId(receipt.Id)) ||
                    !states.TryGetValue(ValidId(receipt.StandId), out var state))
                    throw new ArgumentException("Invalid receipt, stand reference or event order.");

                previous = receipt.Minute;
                foreach (var item in receipt.Items)
                {
                    if (item.Units <= 0 ||
                        !state.Required.TryGetValue(ValidId(item.Category), out long required))
                        throw new ArgumentException("Invalid receipt quantity or category.");

                    state.Received.TryGetValue(item.Category, out long before);
                    long after = checked(before + item.Units);
                    state.Received[item.Category] = after;
                    if (before < required && after >= required)
                        state.Completed++;
                }

                if (!state.FirstMinute.HasValue && state.Completed == state.Required.Count)
                    state.FirstMinute = receipt.Minute;
            }

            var releases = new List<Release>(states.Count);
            foreach (var pair in states)
            {
                var state = pair.Value;
                var missing = new List<Item>();
                foreach (var need in state.Required)
                {
                    state.Received.TryGetValue(need.Key, out long units);
                    if (units < need.Value)
                        missing.Add(new Item(need.Key, need.Value - units));
                }
                releases.Add(new Release(pair.Key, state.FirstMinute, missing));
            }
            return (fit.Status, releases.AsReadOnly());
        }
    }
}
