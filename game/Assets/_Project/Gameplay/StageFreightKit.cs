using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightKit
    {
        public readonly struct Line
        {
            public readonly string Sku;
            public readonly long Crates;

            public Line(string sku, long crates)
            {
                Sku = sku;
                Crates = crates;
            }
        }

        public readonly struct Kit
        {
            public readonly string Id;
            public readonly long Stages;
            public readonly IReadOnlyList<Line> PerStage;

            public Kit(string id, long stages, IReadOnlyList<Line> perStage)
            {
                Id = id;
                Stages = stages;
                PerStage = perStage;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Shortage, Complete }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Line> Missing { get; }
            public IReadOnlyList<Line> Surplus { get; }

            internal Result(Status state, List<Line> missing = null, List<Line> surplus = null)
            {
                State = state;
                Missing = missing == null ? Array.Empty<Line>() : missing.AsReadOnly();
                Surplus = surplus == null ? Array.Empty<Line>() : surplus.AsReadOnly();
            }
        }

        // Each kit defines one group of stages. An absent stock SKU means zero crates.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Kit> kits,
            IReadOnlyList<Line> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (kits == null || kits.Count == 0 || stock == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var skus = new HashSet<string>(StringComparer.Ordinal);
            var balance = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var kit in kits)
            {
                if (string.IsNullOrWhiteSpace(kit.Id) || !ids.Add(kit.Id) ||
                    kit.Stages <= 0 || kit.PerStage == null || kit.PerStage.Count == 0)
                    return new Result(Status.InvalidData);

                skus.Clear();
                foreach (var line in kit.PerStage)
                {
                    if (string.IsNullOrWhiteSpace(line.Sku) || !skus.Add(line.Sku) || line.Crates <= 0)
                        return new Result(Status.InvalidData);

                    balance.TryGetValue(line.Sku, out long demand);
                    if (line.Crates > (long.MaxValue - demand) / kit.Stages)
                        return new Result(Status.InvalidData);
                    balance[line.Sku] = demand + line.Crates * kit.Stages;
                }
            }

            skus.Clear();
            foreach (var line in stock)
            {
                if (string.IsNullOrWhiteSpace(line.Sku) || !skus.Add(line.Sku) || line.Crates < 0)
                    return new Result(Status.InvalidData);

                balance.TryGetValue(line.Sku, out long demand);
                balance[line.Sku] = demand - line.Crates;
            }

            var missing = new List<Line>();
            var surplus = new List<Line>();
            foreach (var pair in balance)
            {
                if (pair.Value > 0) missing.Add(new Line(pair.Key, pair.Value));
                if (pair.Value < 0) surplus.Add(new Line(pair.Key, -pair.Value));
            }
            return new Result(missing.Count == 0 ? Status.Complete : Status.Shortage, missing, surplus);
        }
    }
}
