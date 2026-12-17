using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillReserveStops
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, WithinReserveLimit, BelowReserve }

        public readonly struct Leg
        {
            public readonly int ConsumptionMl;
            public readonly int RefuelMl;

            public Leg(int consumptionMl, int refuelMl)
            {
                ConsumptionMl = consumptionMl;
                RefuelMl = refuelMl;
            }
        }

        // Stops are numbered from 1 in route order. Only BelowReserve has a stop and deficit.
        // A deficit includes any fuel missing to reach the stop as well as the reserve.
        public static (Outcome Status, int? FirstStop, long DeficitMl) Check(
            CargoFit.Feature? declared, int capacityMl, int initialMl, int reserveMl,
            IReadOnlyList<Leg> legs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, 0);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Unknown, null, 0);

            if (legs == null || capacityMl <= 0 || initialMl < 0 || initialMl > capacityMl ||
                reserveMl < 0 || reserveMl > capacityMl)
                return (Outcome.InvalidInput, null, 0);

            long fuel = initialMl;
            int? firstStop = null;
            long deficit = 0;
            for (int i = 0; i < legs.Count; i++)
            {
                Leg leg = legs[i];
                if (leg.ConsumptionMl < 0 || leg.RefuelMl < 0 || leg.RefuelMl > capacityMl)
                    return (Outcome.InvalidInput, null, 0);

                fuel -= leg.ConsumptionMl;
                if (!firstStop.HasValue && fuel < reserveMl)
                {
                    firstStop = i + 1;
                    deficit = reserveMl - fuel;
                }

                // An unreachable stop cannot supply fuel. Still validate subsequent leg inputs.
                if (fuel < 0) continue;
                if (leg.RefuelMl > capacityMl - fuel)
                    return (Outcome.InvalidInput, null, 0);
                fuel += leg.RefuelMl;
            }

            return (firstStop.HasValue ? Outcome.BelowReserve : Outcome.WithinReserveLimit,
                firstStop, deficit);
        }
    }
}
