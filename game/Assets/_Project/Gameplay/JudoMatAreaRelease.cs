using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoMatAreaRelease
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

        public sealed class Area
        {
            public string Id;
            public Item[] Required;
        }

        public sealed class Receipt
        {
            public string Id;
            public string AreaId;
            public long Minute;
            public Item[] Items;
        }

        public sealed class Result
        {
            public string AreaId;
            public long? ReadyMinute;
            public Item[] Missing;
        }

        sealed class Progress
        {
            public readonly SortedDictionary<string, long> Required = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public readonly Dictionary<string, long> Received = new Dictionary<string, long>(StringComparer.Ordinal);
            public int Complete;
            public long? ReadyMinute;
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Invalid scenarios throw ArgumentException. A valid shortage leaves ReadyMinute null.
        // Each receipt belongs to one area. Equal minutes retain input order.
        public static (CargoFit.Verdict Status, Result[] Areas) Evaluate(
            CargoFit.Feature? declared, Area[] areas, Receipt[] receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (areas == null || areas.Length == 0 || receipts == null)
                throw new ArgumentException("Expected areas and a receipt log.");

            var states = new SortedDictionary<string, Progress>(StringComparer.Ordinal);
            foreach (var area in areas)
            {
                if (area == null || !ValidId(area.Id) || states.ContainsKey(area.Id) ||
                    area.Required == null || area.Required.Length == 0)
                    throw new ArgumentException("Invalid area or duplicate ID.", nameof(areas));

                var state = new Progress();
                states.Add(area.Id, state);
                foreach (var item in area.Required)
                {
                    if (!ValidId(item.Category) || item.Units <= 0 || state.Required.ContainsKey(item.Category))
                        throw new ArgumentException("Invalid or duplicate requirement.", nameof(areas));
                    state.Required.Add(item.Category, item.Units);
                }
            }

            long previous = 0;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var receipt in receipts)
            {
                if (receipt == null || !ValidId(receipt.Id) || !ids.Add(receipt.Id) ||
                    !ValidId(receipt.AreaId) || !states.TryGetValue(receipt.AreaId, out var state) ||
                    receipt.Minute < previous || receipt.Items == null || receipt.Items.Length == 0)
                    throw new ArgumentException("Invalid receipt, area reference or chronology.", nameof(receipts));

                previous = receipt.Minute;
                var categories = new HashSet<string>(StringComparer.Ordinal);
                foreach (var item in receipt.Items)
                {
                    if (!ValidId(item.Category) || !categories.Add(item.Category) || item.Units <= 0 ||
                        !state.Required.TryGetValue(item.Category, out long need))
                        throw new ArgumentException("Invalid or duplicate receipt category.", nameof(receipts));

                    state.Received.TryGetValue(item.Category, out long before);
                    if (item.Units > long.MaxValue - before)
                        throw new ArgumentException("Receipt total exceeds Int64.", nameof(receipts));
                    long after = before + item.Units;
                    state.Received[item.Category] = after;
                    if (before < need && after >= need) state.Complete++;
                }

                if (state.Complete == state.Required.Count && !state.ReadyMinute.HasValue)
                    state.ReadyMinute = receipt.Minute;
            }

            var results = new List<Result>();
            foreach (var pair in states)
            {
                var state = pair.Value;
                var missing = new List<Item>();
                foreach (var item in state.Required)
                {
                    state.Received.TryGetValue(item.Key, out long units);
                    if (units < item.Value) missing.Add(new Item(item.Key, item.Value - units));
                }
                results.Add(new Result { AreaId = pair.Key, ReadyMinute = state.ReadyMinute, Missing = missing.ToArray() });
            }
            return (fit.Status, results.ToArray());
        }
    }
}
