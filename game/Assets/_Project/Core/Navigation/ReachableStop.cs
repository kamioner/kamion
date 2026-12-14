using System;

namespace Game.Core.Navigation
{
    public static class ReachableStop
    {
        // One row per junction in travel order. Road cost starts at the previous
        // junction (initially the truck). Access is for this direction only.
        public readonly struct Candidate
        {
            public readonly float DistanceM;
            public readonly decimal? RoadLitres, ApproachLitres;
            public readonly bool HasAccess;

            public Candidate(float distanceM, decimal? roadLitres, decimal? approachLitres, bool hasAccess)
            {
                DistanceM = distanceM;
                RoadLitres = roadLitres;
                ApproachLitres = approachLitres;
                HasAccess = hasAccess;
            }
        }

        public readonly struct Estimate
        {
            public readonly decimal CumulativeLitres, ApproachLitres;
            public readonly bool Reachable;

            internal Estimate(decimal cumulative, decimal approach, bool reachable)
            {
                CumulativeLitres = cumulative;
                ApproachLitres = approach;
                Reachable = reachable;
            }
        }

        // Only estimates[0..evaluated) are valid. A short prefix means incomplete
        // data. Return -1 when no stop in the known prefix can be reached.
        public static int FindLast(ReadOnlySpan<Candidate> route, decimal fuelLitres,
            Span<Estimate> estimates, out int evaluated)
        {
            if (estimates.Length < route.Length)
                throw new ArgumentException("Provide one estimate per stop.", nameof(estimates));
            if (fuelLitres < 0) throw new ArgumentOutOfRangeException(nameof(fuelLitres));

            int last = -1;
            decimal cumulative = 0;
            float previousM = 0;
            for (evaluated = 0; evaluated < route.Length; evaluated++)
            {
                var stop = route[evaluated];
                if (!(stop.DistanceM >= previousM) || float.IsInfinity(stop.DistanceM) ||
                    !(stop.RoadLitres >= 0) || !(stop.ApproachLitres >= 0))
                    break;

                previousM = stop.DistanceM;
                cumulative += stop.RoadLitres.Value;
                decimal approach = stop.ApproachLitres.Value;
                bool reachable = stop.HasAccess && approach <= fuelLitres - cumulative;
                estimates[evaluated] = new Estimate(cumulative, approach, reachable);
                if (reachable) last = evaluated;
            }
            return last;
        }
    }
}
