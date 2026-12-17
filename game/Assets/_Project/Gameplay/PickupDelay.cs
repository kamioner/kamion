using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupDelay
    {
        public enum Status { Unknown, Incompatible, Invalid, Overflow, Calculated }

        public readonly struct Stop
        {
            public readonly long? TravelMinutes;
            public readonly long? ReadyMinute;
            public readonly long? ServiceMinutes;

            public Stop(long? travelMinutes, long? readyMinute, long? serviceMinutes)
            {
                TravelMinutes = travelMinutes;
                ReadyMinute = readyMinute;
                ServiceMinutes = serviceMinutes;
            }

            internal long Leave(long departure)
            {
                checked
                {
                    long arrival = departure + TravelMinutes.Value;
                    return Math.Max(arrival, ReadyMinute.Value) + ServiceMinutes.Value;
                }
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? PlannedArrival;
            public readonly long? DelayedArrival;
            public readonly long? RemainingMinutes;
            public readonly long? AbsorbedMinutes;

            internal Result(Status state)
            {
                State = state;
                PlannedArrival = DelayedArrival = RemainingMinutes = AbsorbedMinutes = null;
            }

            internal Result(long planned, long delayed, long delay)
            {
                State = Status.Calculated;
                PlannedArrival = planned;
                DelayedArrival = delayed;
                RemainingMinutes = delayed - planned;
                AbsorbedMinutes = delay - RemainingMinutes;
            }
        }

        // Absolute simulation minutes never wrap at midnight. Stops are in route order.
        // An empty route goes directly from the current stop to the recipient.
        public static Result Calculate(CargoFit.Feature? declared, long? departureMinute,
            long? delayMinutes, IReadOnlyList<Stop> stops, long? finalTravelMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (departureMinute == null || delayMinutes == null || stops == null || finalTravelMinutes == null)
                return new Result(Status.Unknown);
            if (departureMinute < 0 || delayMinutes < 0 || finalTravelMinutes < 0)
                return new Result(Status.Invalid);

            try
            {
                checked
                {
                    long planned = departureMinute.Value;
                    long delayed = planned + delayMinutes.Value;
                    for (int i = 0; i < stops.Count; i++)
                    {
                        Stop stop = stops[i];
                        if (stop.TravelMinutes == null || stop.ReadyMinute == null || stop.ServiceMinutes == null)
                            return new Result(Status.Unknown);
                        if (stop.TravelMinutes < 0 || stop.ReadyMinute < 0 || stop.ServiceMinutes < 0)
                            return new Result(Status.Invalid);

                        planned = stop.Leave(planned);
                        delayed = stop.Leave(delayed);
                    }

                    return new Result(planned + finalTravelMinutes.Value,
                        delayed + finalTravelMinutes.Value, delayMinutes.Value);
                }
            }
            catch (OverflowException)
            {
                return new Result(Status.Overflow);
            }
        }
    }
}
