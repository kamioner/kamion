using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelBayAccess
    {
        public enum Outcome { NotEvaluated, InvalidData, Success }

        public readonly struct Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<string> Blockers { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, IReadOnlyList<string> blockers = null)
            {
                Fit = fit;
                Status = status;
                Blockers = blockers ?? Array.Empty<string>();
            }
        }

        // Lanes run from the doors inward. Every valid load permits temporary removal.
        public static Result Plan(CargoFit.Feature? declared,
            IReadOnlyList<IReadOnlyList<string>> lanes, IEnumerable<string> stopIds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (lanes == null || stopIds == null || lanes.Count < 0)
                return invalid;

            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in stopIds)
            {
                if (string.IsNullOrWhiteSpace(id)) return invalid;
                targets.Add(id);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var blockers = new List<string>();
            foreach (var lane in lanes)
            {
                if (lane == null || lane.Count < 0) return invalid;
                int deepest = -1;
                for (int i = 0; i < lane.Count; i++)
                {
                    string id = lane[i];
                    if (string.IsNullOrWhiteSpace(id) || !seen.Add(id)) return invalid;
                    if (targets.Contains(id)) deepest = i;
                }

                for (int i = 0; i < deepest; i++)
                    if (!targets.Contains(lane[i])) blockers.Add(lane[i]);
            }

            return targets.IsSubsetOf(seen)
                ? new Result(fit, Outcome.Success, blockers.AsReadOnly())
                : invalid;
        }
    }
}
