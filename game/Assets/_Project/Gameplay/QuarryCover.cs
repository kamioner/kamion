using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryCover
    {
        public enum Change { Keep, Open, Close }
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Segment
        {
            public readonly string Id;
            public readonly long LengthMeters;
            public readonly bool RequiresCover;
            public readonly Change AtStart;

            public Segment(string id, long lengthMeters, bool requiresCover, Change atStart = Change.Keep)
            {
                Id = id;
                LengthMeters = lengthMeters;
                RequiresCover = requiresCover;
                AtStart = atStart;
            }
        }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly string FirstViolationId;
            // Start of first violation, or finish on success. No distance for rejected input.
            public readonly long? MetersFromStart;

            internal Result(Status outcome, string firstViolationId = null, long? metersFromStart = null)
            {
                Outcome = outcome;
                FirstViolationId = firstViolationId;
                MetersFromStart = metersFromStart;
            }
        }

        // Route order is authoritative. Each change applies to [start, end) and persists.
        public static Result Check(CargoFit.Feature? declared, bool initiallyCovered,
            IReadOnlyList<Segment> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);
            if (route == null || route.Count == 0) return new Result(Status.InvalidInput);

            bool covered = initiallyCovered;
            long meters = 0;
            Result? violation = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var segment in route)
            {
                if (string.IsNullOrWhiteSpace(segment.Id) || !ids.Add(segment.Id) ||
                    segment.LengthMeters <= 0 || segment.LengthMeters > long.MaxValue - meters)
                    return new Result(Status.InvalidInput);

                switch (segment.AtStart)
                {
                    case Change.Keep: break;
                    case Change.Open: covered = false; break;
                    case Change.Close: covered = true; break;
                    default: return new Result(Status.InvalidInput);
                }

                // Keep validating the tail even after finding the first violation.
                if (!violation.HasValue && segment.RequiresCover && !covered)
                    violation = new Result(Status.NoSolution, segment.Id, meters);
                meters += segment.LengthMeters;
            }
            return violation ?? new Result(Status.Success, metersFromStart: meters);
        }
    }
}
