using System.Collections.Generic;
using static Game.Gameplay.CargoFit;

namespace Game.Gameplay
{
    public static class TrailerRoundTrip
    {
        public static (Verdict Status,
            (Verdict Status, IReadOnlyList<Feature> Missing) Outbound,
            (Verdict Status, IReadOnlyList<Feature> Missing) Inbound)
            Check(Feature? outboundRequired, Feature? inboundRequired, Feature? declared)
        {
            var outbound = CargoFit.Check(outboundRequired, declared);
            var inbound = CargoFit.Check(inboundRequired, declared);
            return (Combine(outbound.Status, inbound.Status), outbound, inbound);
        }

        static Verdict Combine(Verdict outbound, Verdict inbound)
        {
            if (outbound == Verdict.Incompatible || inbound == Verdict.Incompatible)
                return Verdict.Incompatible;
            if (outbound == Verdict.Compatible && inbound == Verdict.Compatible)
                return Verdict.Compatible;
            return Verdict.Unknown;
        }
    }
}
