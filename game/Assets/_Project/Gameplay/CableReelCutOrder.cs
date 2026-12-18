using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelCutOrder
    {
        public readonly struct Segment
        {
            public readonly string Id;
            public readonly int Meters;

            public Segment(string id, int meters)
            {
                Id = id;
                Meters = meters;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, InsufficientCable, Completed }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int? RemainingMeters { get; }
            public IReadOnlyList<string> CompletedIds { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? remaining = null,
                List<string> completed = null)
            {
                Fit = fit;
                Status = status;
                RemainingMeters = remaining;
                CompletedIds = completed == null
                    ? (IReadOnlyList<string>)Array.Empty<string>()
                    : completed.AsReadOnly();
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, int reelMeters,
            int allowanceMeters, IReadOnlyList<Segment> order)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (reelMeters < 0 || allowanceMeters < 0 || order == null || order.Count == 0)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var segment in order)
                if (segment.Meters <= 0 || string.IsNullOrWhiteSpace(segment.Id) || !ids.Add(segment.Id))
                    return new Result(fit, Outcome.InvalidData);

            var completed = new List<string>();
            int remaining = reelMeters;
            foreach (var segment in order)
            {
                // Odejmowanie dodatniej d?ugo?ci od nieujemnej reszty mie?ci si? w int.
                int after = remaining - segment.Meters;
                if (after != 0 && after < allowanceMeters)
                    return new Result(fit, Outcome.InsufficientCable, remaining, completed);

                remaining = after == 0 ? 0 : after - allowanceMeters;
                completed.Add(segment.Id);
            }

            return new Result(fit, Outcome.Completed, remaining, completed);
        }
    }
}
