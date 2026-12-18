using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitStack
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string StopId;

            public Crate(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Result
        {
            public Status Outcome { get; }
            public IReadOnlyList<string> RemovedIds { get; }
            public int Count => RemovedIds.Count;

            internal Result(Status outcome, IReadOnlyList<string> ids = null)
            {
                Outcome = outcome;
                RemovedIds = ids ?? Array.Empty<string>();
            }
        }

        // Stacks and crates are in removal order, top first. Crate IDs are globally unique.
        public static Result Plan(CargoFit.Feature? declared, string stopId, Crate[][] stacks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (string.IsNullOrWhiteSpace(stopId) || stacks == null)
                return new Result(Status.InvalidInput);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var removed = new List<string>();
            bool found = false;
            foreach (var stack in stacks)
            {
                if (stack == null) return new Result(Status.InvalidInput);
                int deepest = -1;
                for (int i = 0; i < stack.Length; i++)
                {
                    var crate = stack[i];
                    if (string.IsNullOrWhiteSpace(crate.Id) || string.IsNullOrWhiteSpace(crate.StopId)
                        || seen.Count == int.MaxValue || !seen.Add(crate.Id))
                        return new Result(Status.InvalidInput);
                    if (string.Equals(crate.StopId, stopId, StringComparison.Ordinal))
                        deepest = i;
                }

                if (deepest < 0) continue;
                found = true;
                // Each blocker above the last delivery stays off until this stack is done.
                for (int i = 0; i < deepest; i++)
                    if (!string.Equals(stack[i].StopId, stopId, StringComparison.Ordinal))
                        removed.Add(stack[i].Id);
            }

            return found ? new Result(Status.Success, removed.AsReadOnly())
                         : new Result(Status.NoSolution);
        }
    }
}
