using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitPairs
    {
        public enum Side { Left, Right }
        public enum Outcome { Skipped, InvalidInput, NoSolution, Success }

        public readonly struct Part
        {
            public readonly string WorkId;
            public readonly string EditionId;
            public readonly Side Side;

            public Part(string workId, string editionId, Side side)
            {
                WorkId = workId;
                EditionId = editionId;
                Side = side;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<(Part Left, Part Right)> Pairs;
            public readonly IReadOnlyList<Part> Orphans;

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<(Part, Part)> pairs = null, List<Part> orphans = null)
            {
                Fit = fit;
                Status = status;
                Pairs = pairs == null ? Array.Empty<(Part, Part)>() : pairs.AsReadOnly();
                Orphans = orphans == null ? Array.Empty<Part>() : orphans.AsReadOnly();
            }
        }

        public static Result Match(IReadOnlyList<Part> parts, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            if (parts == null || parts.Count < 0)
                return new Result(fit, Outcome.InvalidInput);

            var groups = new SortedDictionary<(string Work, string Edition), (Part? Left, Part? Right)>(
                Comparer<(string Work, string Edition)>.Create((a, b) =>
                {
                    int order = string.CompareOrdinal(a.Work, b.Work);
                    return order != 0 ? order : string.CompareOrdinal(a.Edition, b.Edition);
                }));

            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part.WorkId) || string.IsNullOrWhiteSpace(part.EditionId))
                    return new Result(fit, Outcome.InvalidInput);

                var key = (part.WorkId, part.EditionId);
                groups.TryGetValue(key, out var group);
                if (part.Side == Side.Left && !group.Left.HasValue)
                    group.Left = part;
                else if (part.Side == Side.Right && !group.Right.HasValue)
                    group.Right = part;
                else
                    return new Result(fit, Outcome.InvalidInput);
                groups[key] = group;
            }

            var pairs = new List<(Part, Part)>();
            var orphans = new List<Part>();
            foreach (var group in groups.Values)
            {
                if (group.Left.HasValue && group.Right.HasValue)
                    pairs.Add((group.Left.Value, group.Right.Value));
                else
                    orphans.Add(group.Left ?? group.Right.Value);
            }

            return new Result(fit, pairs.Count == 0 ? Outcome.NoSolution : Outcome.Success, pairs, orphans);
        }
    }
}
