using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandPickupWait
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long DismantleMinutes;
            public readonly long LoadMinutes;

            public Batch(string id, long dismantleMinutes, long loadMinutes)
            {
                Id = id;
                DismantleMinutes = dismantleMinutes;
                LoadMinutes = loadMinutes;
            }
        }

        public readonly struct Pickup
        {
            public readonly long WaitMinutes;
            public readonly long DepartureMinute;

            internal Pickup(long waitMinutes, long departureMinute)
            {
                WaitMinutes = waitMinutes;
                DepartureMinute = departureMinute;
            }
        }

        // Absolute simulation minutes. Invalid data throws only after the pallet check.
        public static (CargoFit.Verdict Status, Pickup? Result) Calculate(
            CargoFit.Feature? declared, long audienceExitMinute, long crewArrivalMinute,
            long truckArrivalMinute, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (audienceExitMinute < 0) throw new ArgumentOutOfRangeException(nameof(audienceExitMinute));
            if (crewArrivalMinute < 0) throw new ArgumentOutOfRangeException(nameof(crewArrivalMinute));
            if (truckArrivalMinute < 0) throw new ArgumentOutOfRangeException(nameof(truckArrivalMinute));
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (batches.Count == 0) throw new ArgumentException("Expected a pickup batch.", nameof(batches));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long ready = Math.Max(audienceExitMinute, crewArrivalMinute);
            long truckFree = truckArrivalMinute;
            long wait = 0;
            checked
            {
                foreach (var batch in batches)
                {
                    if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id))
                        throw new ArgumentException("Batch IDs must be present and unique.", nameof(batches));
                    if (batch.DismantleMinutes <= 0 || batch.LoadMinutes <= 0)
                        throw new ArgumentOutOfRangeException(nameof(batches), "Durations must be positive.");

                    // The crew continues in input order while the truck loads the previous batch.
                    ready += batch.DismantleMinutes;
                    long loadStart = Math.Max(ready, truckFree);
                    wait += loadStart - truckFree;
                    truckFree = loadStart + batch.LoadMinutes;
                }
            }
            return (fit.Status, new Pickup(wait, truckFree));
        }
    }
}
