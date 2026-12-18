using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelYardBalance
    {
        public readonly struct Location
        {
            public readonly string ReelId;
            public readonly string YardId;

            public Location(string reelId, string yardId)
            {
                ReelId = reelId;
                YardId = yardId;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(ReelId) &&
                                   !string.IsNullOrWhiteSpace(YardId);
        }

        public enum Outcome { Skipped, InvalidData, Completed }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Extra { get; }
            public IReadOnlyList<string> Moved { get; }
            public IReadOnlyList<string> Ambiguous { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<string> missing = null, List<string> extra = null,
                List<string> moved = null, List<string> ambiguous = null)
            {
                Fit = fit;
                Status = status;
                Missing = missing?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Extra = extra?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Moved = moved?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Ambiguous = ambiguous?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
            }
        }

        public static Result Compare(CargoFit.Feature? declared,
            IReadOnlyList<Location> expected, IReadOnlyList<Location> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);
            if (expected == null || scans == null)
                return new Result(fit, Outcome.InvalidData);

            var reels = new SortedDictionary<string, (string Plan, string Actual, bool Conflict)>(
                StringComparer.Ordinal);
            foreach (var item in expected)
            {
                if (!item.Valid || reels.ContainsKey(item.ReelId))
                    return new Result(fit, Outcome.InvalidData);
                reels.Add(item.ReelId, (item.YardId, null, false));
            }

            foreach (var scan in scans)
            {
                if (!scan.Valid)
                    return new Result(fit, Outcome.InvalidData);
                reels.TryGetValue(scan.ReelId, out var state);
                if (state.Actual == null)
                    state.Actual = scan.YardId;
                else if (state.Actual != scan.YardId)
                    state.Conflict = true;
                reels[scan.ReelId] = state;
            }

            var missing = new List<string>();
            var extra = new List<string>();
            var moved = new List<string>();
            var ambiguous = new List<string>();
            foreach (var pair in reels)
            {
                var state = pair.Value;
                if (state.Conflict) ambiguous.Add(pair.Key);
                else if (state.Actual == null) missing.Add(pair.Key);
                else if (state.Plan == null) extra.Add(pair.Key);
                else if (state.Plan != state.Actual) moved.Add(pair.Key);
            }
            return new Result(fit, Outcome.Completed, missing, extra, moved, ambiguous);
        }
    }
}
