using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoReceipt
    {
        public enum Status { Blocked, InvalidDocument, Valid }
        public enum Decision { Accept, Refuse }

        public readonly struct Item
        {
            public readonly string Id;
            public readonly int Cartons;

            public Item(string id, int cartons)
            {
                Id = id;
                Cartons = cartons;
            }
        }

        public readonly struct Entry
        {
            public readonly string ItemId;
            public readonly Decision Action;
            public readonly int Cartons;
            public readonly string Reason;

            public Entry(string itemId, Decision action, int cartons, string reason = null)
            {
                ItemId = itemId;
                Action = action;
                Cartons = cartons;
                Reason = reason;
            }
        }

        public sealed class Line
        {
            public string Id { get; }
            public int Accepted { get; private set; }
            public int Refused { get; private set; }
            public int Unsettled { get; private set; }
            public IReadOnlyList<Entry> Refusals { get; }
            private readonly List<Entry> refusals = new List<Entry>();

            internal Line(Item item)
            {
                Id = item.Id;
                Unsettled = item.Cartons;
                Refusals = refusals.AsReadOnly();
            }

            internal bool TryApply(Entry entry)
            {
                // Both counters stay bounded by the original quantity, even at int.MaxValue.
                if (entry.Cartons <= 0 || entry.Cartons > Unsettled) return false;
                switch (entry.Action)
                {
                    case Decision.Accept:
                        if (!string.IsNullOrEmpty(entry.Reason)) return false;
                        Accepted += entry.Cartons;
                        break;
                    case Decision.Refuse:
                        if (string.IsNullOrWhiteSpace(entry.Reason)) return false;
                        refusals.Add(entry);
                        Refused += entry.Cartons;
                        break;
                    default:
                        return false;
                }
                Unsettled -= entry.Cartons;
                return true;
            }
        }

        // Lines use ordinal ID order. Refusals retain document order within each line.
        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Line> Lines) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Item> delivery, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, Array.Empty<Line>());

            var invalid = (fit, Status.InvalidDocument, Array.Empty<Line>());
            if (delivery == null || delivery.Count == 0 || entries == null) return invalid;

            var lines = new SortedDictionary<string, Line>(StringComparer.Ordinal);
            foreach (var item in delivery)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() ||
                    item.Cartons <= 0 || lines.ContainsKey(item.Id)) return invalid;
                lines.Add(item.Id, new Line(item));
            }

            foreach (var entry in entries)
            {
                if (entry.ItemId == null || !lines.TryGetValue(entry.ItemId, out var line) ||
                    !line.TryApply(entry)) return invalid;
            }

            return (fit, Status.Valid, new List<Line>(lines.Values).AsReadOnly());
        }
    }
}
