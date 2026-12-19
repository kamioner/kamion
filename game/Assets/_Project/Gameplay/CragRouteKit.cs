using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragRouteKit
    {
        public readonly struct Item
        {
            public readonly string ColorId;
            public readonly string ShapeId;
            public readonly long Count;

            public Item(string colorId, string shapeId, long count)
            {
                ColorId = colorId;
                ShapeId = shapeId;
                Count = count;
            }

            internal (string Color, string Shape) Key => (ColorId, ShapeId);
            internal bool ValidIds => Valid(ColorId) && Valid(ShapeId);

            private static bool Valid(string id) =>
                !string.IsNullOrWhiteSpace(id) && id == id.Trim();
        }

        public enum Outcome { Blocked, InvalidData, InsufficientStock, Ready }

        public sealed class Plan
        {
            public long Copies { get; }
            public IReadOnlyList<Item> Missing { get; }

            internal Plan(long copies, List<Item> missing)
            {
                Copies = copies;
                Missing = missing.AsReadOnly();
            }
        }

        // Repeated recipe lines add demand. Stock is a snapshot with one row per
        // color and shape. An absent pair has zero stock.
        public static (CargoFit.Verdict Verdict, Outcome Status, Plan Plan) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Item> recipe, IReadOnlyList<Item> stock)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);

            var invalid = (verdict, Outcome.InvalidData, (Plan)null);
            if (recipe == null || recipe.Count == 0 || stock == null)
                return invalid;

            var demand = new Dictionary<(string Color, string Shape), long>();
            foreach (var item in recipe)
            {
                demand.TryGetValue(item.Key, out long total);
                if (!item.ValidIds || item.Count <= 0 || item.Count > long.MaxValue - total)
                    return invalid;
                demand[item.Key] = total + item.Count;
            }

            var available = new Dictionary<(string Color, string Shape), long>();
            foreach (var item in stock)
            {
                if (!item.ValidIds || item.Count < 0 || !available.TryAdd(item.Key, item.Count))
                    return invalid;
            }

            long copies = long.MaxValue;
            foreach (var entry in demand)
            {
                available.TryGetValue(entry.Key, out long count);
                copies = Math.Min(copies, count / entry.Value);
            }

            var missing = new List<Item>();
            foreach (var entry in demand)
            {
                available.TryGetValue(entry.Key, out long count);
                // Consumption fits in stock even when copies + 1 would overflow.
                long remaining = count - copies * entry.Value;
                if (remaining < entry.Value)
                    missing.Add(new Item(entry.Key.Color, entry.Key.Shape, entry.Value - remaining));
            }
            missing.Sort((a, b) =>
            {
                int color = string.CompareOrdinal(a.ColorId, b.ColorId);
                return color != 0 ? color : string.CompareOrdinal(a.ShapeId, b.ShapeId);
            });

            return (verdict, copies == 0 ? Outcome.InsufficientStock : Outcome.Ready,
                new Plan(copies, missing));
        }
    }
}
