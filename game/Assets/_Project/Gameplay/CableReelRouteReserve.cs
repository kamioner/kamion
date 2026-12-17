using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelRouteReserve
    {
        public readonly struct Segment
        {
            public readonly string Id;
            public readonly long Meters;

            public Segment(string id, long meters)
            {
                Id = id;
                Meters = meters;
            }
        }

        public enum Outcome { NotCalculated, InvalidData, Sufficient, Insufficient }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly long? RequiredMeters;
            public readonly string FirstShortSegmentId;

            internal Result(CargoFit.Verdict fit, Outcome status, long? requiredMeters = null,
                string firstShortSegmentId = null)
            {
                Fit = fit;
                Status = status;
                RequiredMeters = requiredMeters;
                FirstShortSegmentId = firstShortSegmentId;
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<Segment> route,
            long reelMeters, long startReserveMeters, long endReserveMeters, long nodeReserveMeters)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotCalculated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (route == null || route.Count == 0 || reelMeters < 0 ||
                startReserveMeters < 0 || endReserveMeters < 0 || nodeReserveMeters < 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long requiredMeters = startReserveMeters;
            string firstShort = null;
            for (int i = 0; i < route.Count; i++)
            {
                Segment segment = route[i];
                if (string.IsNullOrWhiteSpace(segment.Id) || !ids.Add(segment.Id) || segment.Meters <= 0)
                    return invalid;

                // Each segment pays for the reserve at its destination.
                long reserve = i == route.Count - 1 ? endReserveMeters : nodeReserveMeters;
                if (segment.Meters > long.MaxValue - requiredMeters - reserve)
                    return invalid;

                requiredMeters += segment.Meters + reserve;
                if (firstShort == null && requiredMeters > reelMeters)
                    firstShort = segment.Id;
            }

            return new Result(fit, firstShort == null ? Outcome.Sufficient : Outcome.Insufficient,
                requiredMeters, firstShort);
        }
    }
}
