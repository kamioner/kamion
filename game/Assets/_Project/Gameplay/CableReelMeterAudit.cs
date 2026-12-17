using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelMeterAudit
    {
        public enum Direction { Increasing, Decreasing }
        public enum Outcome { Skipped, InvalidData, NoSolution, Passed, Mismatch }

        public readonly struct Reel
        {
            public readonly string Id;
            public readonly Direction Numbering;
            public readonly IReadOnlyList<int> MarksM;
            public readonly IReadOnlyList<int> IssuesM;

            // IssuesM[i] covers the interval from MarksM[i] to MarksM[i + 1].
            public Reel(string id, Direction numbering, IReadOnlyList<int> marksM,
                IReadOnlyList<int> issuesM)
            {
                Id = id;
                Numbering = numbering;
                MarksM = marksM;
                IssuesM = issuesM;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            // Only Mismatch has a reel, a one-based step and a signed deviation.
            public readonly string ReelId;
            public readonly int? Step;
            public readonly long? DeviationM;

            internal Result(CargoFit.Verdict fit, Outcome status, string reelId = null,
                int? step = null, long? deviationM = null)
            {
                Fit = fit;
                Status = status;
                ReelId = reelId;
                Step = step;
                DeviationM = deviationM;
            }
        }

        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Reel> reels, int toleranceM)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (reels == null || toleranceM < 0) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var first = new Result(fit, Outcome.Passed);
            bool incomplete = reels.Count == 0;
            foreach (var reel in reels)
            {
                var marks = reel.MarksM;
                var issues = reel.IssuesM;
                if (string.IsNullOrWhiteSpace(reel.Id) || !ids.Add(reel.Id) ||
                    (reel.Numbering != Direction.Increasing && reel.Numbering != Direction.Decreasing) ||
                    marks == null || issues == null || issues.Count != Math.Max(0, marks.Count - 1))
                    return invalid;

                if (marks.Count > 0 && marks[0] < 0) return invalid;
                incomplete |= issues.Count == 0;
                for (int i = 0; i < issues.Count; i++)
                {
                    if (marks[i + 1] < 0 || issues[i] < 0) return invalid;
                    // Widen before subtraction. A backwards step minus an issue can exceed Int32.
                    long change = (long)marks[i + 1] - marks[i];
                    if (reel.Numbering == Direction.Decreasing) change = -change;
                    long deviation = change - issues[i];
                    if (change >= 0 && Math.Abs(deviation) <= toleranceM) continue;

                    int step = i + 1;
                    if (!first.Step.HasValue || step < first.Step.Value ||
                        (step == first.Step.Value && string.CompareOrdinal(reel.Id, first.ReelId) < 0))
                        first = new Result(fit, Outcome.Mismatch, reel.Id, step, deviation);
                }
            }

            // A partial history cannot certify the first failure across all reels.
            return incomplete ? new Result(fit, Outcome.NoSolution) : first;
        }
    }
}
