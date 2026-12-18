using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenRoomSets
    {
        public enum Outcome { NotEvaluated, InvalidData, InsufficientStock, Ready }

        public readonly struct Pieces
        {
            public readonly string Id;
            public readonly long Count;

            public Pieces(string id, long count)
            {
                Id = id;
                Count = count;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly long CompleteSets;
            public readonly IReadOnlyList<Pieces> Shortages;

            internal Result(CargoFit.Verdict fit, Outcome status, long completeSets = 0,
                IReadOnlyList<Pieces> shortages = null)
            {
                Fit = fit;
                Status = status;
                CompleteSets = completeSets;
                Shortages = shortages ?? Array.Empty<Pieces>();
            }
        }

        // Stock is a snapshot with one balance per kind. Missing kinds have zero stock.
        public static Result Check(CargoFit.Feature? declared, long ordered,
            IReadOnlyList<Pieces> recipe, IReadOnlyList<Pieces> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (ordered <= 0 || recipe == null || recipe.Count == 0 || stock == null)
                return invalid;

            var available = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Count < 0 ||
                    !available.TryAdd(item.Id, item.Count))
                    return invalid;
            }

            var kinds = new HashSet<string>(StringComparer.Ordinal);
            var shortages = new List<Pieces>();
            long complete = ordered;
            foreach (var item in recipe)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !kinds.Add(item.Id) ||
                    item.Count <= 0 || item.Count > long.MaxValue / ordered)
                    return invalid;

                available.TryGetValue(item.Id, out long count);
                complete = Math.Min(complete, count / item.Count);
                long required = ordered * item.Count;
                if (required > count)
                    shortages.Add(new Pieces(item.Id, required - count));
            }

            shortages.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var status = complete == ordered ? Outcome.Ready : Outcome.InsufficientStock;
            return new Result(fit, status, complete, shortages.AsReadOnly());
        }
    }
}
