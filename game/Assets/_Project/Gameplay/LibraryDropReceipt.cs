using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // One branch per call. Each manifest ID represents exactly one physical copy.
    public static class LibraryDropReceipt
    {
        public enum Outcome { NotEvaluated, InvalidData, NoSolution, Success }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Refused { get; }
            public IReadOnlyList<string> Unanswered { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Conflicts { get; }
            public IReadOnlyList<string> OnTruck { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<string> accepted = null, List<string> refused = null,
                List<string> unanswered = null, List<string> foreign = null,
                List<string> conflicts = null, List<string> onTruck = null)
            {
                Fit = fit;
                Status = status;
                Accepted = Freeze(accepted);
                Refused = Freeze(refused);
                Unanswered = Freeze(unanswered);
                Foreign = Freeze(foreign);
                Conflicts = Freeze(conflicts);
                OnTruck = Freeze(onTruck);
            }

            private static IReadOnlyList<string> Freeze(List<string> ids)
            {
                if (ids == null) return Array.Empty<string>();
                return ids.AsReadOnly();
            }
        }

        // Repeated signatures agree by default. Opposite signatures prevent
        // a unique settlement, but leave unrelated copies independently classified.
        public static Result Check(CargoFit.Feature? declared, string[] manifest,
            string[] signedAcceptances, string[] signedRefusals)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (manifest == null || signedAcceptances == null || signedRefusals == null ||
                (long)manifest.Length + signedAcceptances.Length + signedRefusals.Length > int.MaxValue)
                return new Result(fit, Outcome.InvalidData);

            var copies = new HashSet<string>(manifest, StringComparer.Ordinal);
            var yes = new HashSet<string>(signedAcceptances, StringComparer.Ordinal);
            var no = new HashSet<string>(signedRefusals, StringComparer.Ordinal);
            var ids = new SortedSet<string>(copies, StringComparer.Ordinal);
            ids.UnionWith(yes);
            ids.UnionWith(no);
            if (copies.Count != manifest.Length || System.Linq.Enumerable.Any(ids, string.IsNullOrWhiteSpace))
                return new Result(fit, Outcome.InvalidData);

            var accepted = new List<string>();
            var refused = new List<string>();
            var unanswered = new List<string>();
            var foreign = new List<string>();
            var conflicts = new List<string>();
            var onTruck = new List<string>();
            foreach (string id in ids)
            {
                bool accept = yes.Contains(id);
                bool refuse = no.Contains(id);
                if (accept && refuse) conflicts.Add(id);
                if (!copies.Contains(id))
                {
                    foreign.Add(id);
                    continue;
                }

                if (accept && !refuse) accepted.Add(id);
                else
                {
                    onTruck.Add(id);
                    if (!accept && refuse) refused.Add(id);
                    if (!accept && !refuse) unanswered.Add(id);
                }
            }

            return new Result(fit, conflicts.Count == 0 ? Outcome.Success : Outcome.NoSolution,
                accepted, refused, unanswered, foreign, conflicts, onTruck);
        }
    }
}
