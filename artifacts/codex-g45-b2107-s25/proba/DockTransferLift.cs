using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferLift
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Blocked, Complete }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long Kg;

            public Pallet(string id, long kg) => (Id, Kg) = (id, kg);
        }

        public readonly struct Trip
        {
            public readonly IReadOnlyList<Pallet> Pallets;
            public readonly long Kg;

            internal Trip(List<Pallet> pallets, long kg) => (Pallets, Kg) = (pallets.AsReadOnly(), kg);
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly IReadOnlyList<Trip> Trips;
            public readonly string BlockedId;

            internal Result(Status state, List<Trip> trips = null, string blockedId = null)
            {
                State = state;
                Trips = trips == null ? Array.Empty<Trip>() : trips.AsReadOnly();
                BlockedId = blockedId;
            }
        }

        // A blocked plan includes the entire transferable prefix. The suffix is never inspected.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue,
            int maxPallets, long maxKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible);
            if (queue == null || maxPallets <= 0 || maxKg <= 0)
                return new Result(Status.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var trips = new List<Trip>();
            var load = new List<Pallet>();
            long kg = 0;
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) || pallet.Kg <= 0)
                    return new Result(Status.InvalidInput);

                // Compare remaining capacity before adding, even at long.MaxValue.
                if (load.Count == maxPallets || pallet.Kg > maxKg - kg)
                {
                    if (load.Count > 0) trips.Add(new Trip(load, kg));
                    if (pallet.Kg > maxKg)
                        return new Result(Status.Blocked, trips, pallet.Id);
                    load = new List<Pallet>();
                    kg = 0;
                }
                load.Add(pallet);
                kg += pallet.Kg;
            }
            if (load.Count > 0) trips.Add(new Trip(load, kg));
            return new Result(Status.Complete, trips);
        }
    }
}
