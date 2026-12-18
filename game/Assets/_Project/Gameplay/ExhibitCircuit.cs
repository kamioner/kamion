using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class ExhibitCircuit
    {
        public enum Outcome { NotEvaluated, InvalidInput, Incomplete, Complete }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public bool CanClose => Status == Outcome.Complete;
            public IReadOnlyList<string> Unvisited { get; }
            public IReadOnlyList<string> Partial { get; }
            public IReadOnlyList<(string Point, string Crate)> Missing { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<string> unvisited = null, List<string> partial = null,
                List<(string, string)> missing = null)
            {
                Fit = fit;
                Status = status;
                Unvisited = unvisited?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Partial = partial?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Missing = missing?.AsReadOnly() ?? (IReadOnlyList<(string, string)>)Array.Empty<(string, string)>();
            }
        }

        // Requirements and receipts are sets. Only a required pair proves a visit.
        public static Result Check(CargoFit.Feature? declared,
            IReadOnlyList<(string Point, string Crate)> required,
            IReadOnlyList<(string Point, string Crate)> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (required == null || required.Count <= 0 || receipts == null ||
                receipts.Count < 0 || required.Any(Invalid) || receipts.Any(Invalid))
                return new Result(fit, Outcome.InvalidInput);

            var received = new HashSet<(string, string)>(receipts);
            var unvisited = new List<string>();
            var partial = new List<string>();
            var missing = new List<(string, string)>();
            var points = required.Distinct().GroupBy(pair => pair.Point)
                .OrderBy(group => group.Key, StringComparer.Ordinal);

            foreach (var point in points)
            {
                bool visited = false;
                int before = missing.Count;
                foreach (var pair in point.OrderBy(pair => pair.Crate, StringComparer.Ordinal))
                {
                    if (received.Contains(pair)) visited = true;
                    else missing.Add(pair);
                }

                if (!visited) unvisited.Add(point.Key);
                else if (missing.Count != before) partial.Add(point.Key);
            }

            return new Result(fit, missing.Count == 0 ? Outcome.Complete : Outcome.Incomplete,
                unvisited, partial, missing);
        }

        private static bool Invalid((string Point, string Crate) pair) =>
            string.IsNullOrWhiteSpace(pair.Point) || string.IsNullOrWhiteSpace(pair.Crate);
    }
}
