using System;
using System.Collections.Generic;
using Pair = System.ValueTuple<string, string>;

namespace Game.Gameplay
{
    public static class BikeLockPairs
    {
        public enum Outcome { Skipped, InvalidInput, NoSolution, Success }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<(string BikeId, string LockId)> Correct { get; }
            public IReadOnlyList<(string BikeId, string LockId)> Missing { get; }
            public IReadOnlyList<(string BikeId, string LockId)> Extra { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<Pair> correct = null, List<Pair> missing = null, List<Pair> extra = null)
            {
                Fit = fit;
                Status = status;
                Correct = correct?.AsReadOnly() ?? (IReadOnlyList<Pair>)Array.Empty<Pair>();
                Missing = missing?.AsReadOnly() ?? (IReadOnlyList<Pair>)Array.Empty<Pair>();
                Extra = extra?.AsReadOnly() ?? (IReadOnlyList<Pair>)Array.Empty<Pair>();
            }
        }

        private static readonly IComparer<Pair> Order = Comparer<Pair>.Create((a, b) =>
        {
            int bike = string.CompareOrdinal(a.Item1, b.Item1);
            return bike != 0 ? bike : string.CompareOrdinal(a.Item2, b.Item2);
        });

        // Each manifest entry identifies one kit. Repeated scans have no effect.
        public static Result Compare(CargoFit.Feature? declared,
            IReadOnlyList<(string BikeId, string LockId)> manifest,
            IReadOnlyList<(string BikeId, string LockId)> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            if (manifest == null || scans == null || manifest.Count < 0 || scans.Count < 0)
                return new Result(fit, Outcome.InvalidInput);

            var expected = new SortedSet<Pair>(Order);
            foreach (var pair in manifest)
                if (!Valid(pair) || !expected.Add(pair))
                    return new Result(fit, Outcome.InvalidInput);

            var observed = new SortedSet<Pair>(Order);
            foreach (var pair in scans)
            {
                if (!Valid(pair))
                    return new Result(fit, Outcome.InvalidInput);
                observed.Add(pair);
            }

            var correct = new List<Pair>();
            var missing = new List<Pair>();
            foreach (var pair in expected)
            {
                if (observed.Remove(pair)) correct.Add(pair);
                else missing.Add(pair);
            }

            var status = correct.Count == 0 ? Outcome.NoSolution : Outcome.Success;
            return new Result(fit, status, correct, missing, new List<Pair>(observed));
        }

        private static bool Valid((string BikeId, string LockId) pair) =>
            !string.IsNullOrWhiteSpace(pair.BikeId) && !string.IsNullOrWhiteSpace(pair.LockId);
    }
}
