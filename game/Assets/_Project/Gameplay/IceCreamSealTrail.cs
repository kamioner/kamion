using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamSealTrail
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }
        public enum Reason { None, RemovedSealMismatch, SealAlreadyUsed }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly string Removed;
            public readonly string Applied;

            public Stop(string id, string removed, string applied)
            {
                Id = id;
                Removed = removed;
                Applied = applied;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string StopId;
            public readonly Reason Failure;
            public readonly string FinalSeal;

            internal Result(Status state, string stopId = null, Reason failure = Reason.None,
                string finalSeal = null)
            {
                State = state;
                StopId = stopId;
                Failure = failure;
                FinalSeal = finalSeal;
            }
        }

        // Stops are supplied in route order. An empty route retains the initial seal.
        public static Result Check(CargoFit.Feature? declared, string initialSeal, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            if (string.IsNullOrWhiteSpace(initialSeal) || stops == null)
                return new Result(Status.InvalidInput);

            // Validate the entire input before diagnosing a broken trail.
            foreach (var stop in stops)
                if (string.IsNullOrWhiteSpace(stop.Id) || string.IsNullOrWhiteSpace(stop.Removed) ||
                    string.IsNullOrWhiteSpace(stop.Applied))
                    return new Result(Status.InvalidInput);

            var used = new HashSet<string>(StringComparer.Ordinal) { initialSeal };
            string current = initialSeal;
            foreach (var stop in stops)
            {
                if (!string.Equals(current, stop.Removed, StringComparison.Ordinal))
                    return new Result(Status.NoSolution, stop.Id, Reason.RemovedSealMismatch);
                if (!used.Add(stop.Applied))
                    return new Result(Status.NoSolution, stop.Id, Reason.SealAlreadyUsed);
                current = stop.Applied;
            }
            return new Result(Status.Success, finalSeal: current);
        }
    }
}
