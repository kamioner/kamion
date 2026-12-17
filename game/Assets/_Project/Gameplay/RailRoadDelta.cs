using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailRoadDelta
    {
        public enum Status
        {
            MissingData, Unknown, Incompatible, NoSolution, InvalidDistance, Overflow, Calculated
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? TractorMeters;
            public readonly long? SavedMeters;

            internal Result(Status state, long? tractorMeters = null, long? savedMeters = null)
            {
                State = state;
                TractorMeters = tractorMeters;
                SavedMeters = savedMeters;
            }
        }

        // The caller supplies one selected route. False means no feasible rail service,
        // null means feasibility is unknown. Rail distance belongs only to the trailer.
        public static Result Calculate(CargoFit.Feature? declared, bool? railAvailable,
            long? roadMeters, long? feederMeters, IReadOnlyList<long> emptyTripsMeters,
            long? deliveryMeters)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);

            if (railAvailable == false)
                return new Result(Status.NoSolution);
            if (!railAvailable.HasValue || !roadMeters.HasValue || !feederMeters.HasValue ||
                !deliveryMeters.HasValue || emptyTripsMeters == null)
                return new Result(Status.MissingData);
            if (roadMeters <= 0 || feederMeters < 0 || deliveryMeters < 0)
                return new Result(Status.InvalidDistance);

            try
            {
                checked
                {
                    long tractor = feederMeters.Value + deliveryMeters.Value;
                    for (int i = 0; i < emptyTripsMeters.Count; i++)
                    {
                        long meters = emptyTripsMeters[i];
                        if (meters < 0)
                            return new Result(Status.InvalidDistance);
                        tractor += meters;
                    }
                    return new Result(Status.Calculated, tractor, roadMeters.Value - tractor);
                }
            }
            catch (OverflowException)
            {
                return new Result(Status.Overflow);
            }
        }
    }
}
