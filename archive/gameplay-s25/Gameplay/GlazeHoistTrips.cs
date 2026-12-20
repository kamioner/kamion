using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeHoistTrips
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassGrams;

            public Pallet(string id, long massGrams)
            {
                Id = id;
                MassGrams = massGrams;
            }
        }

        public sealed class Trip
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassGrams { get; }

            internal Trip(List<string> ids, long massGrams)
            {
                PalletIds = ids.AsReadOnly();
                MassGrams = massGrams;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public IReadOnlyList<Trip> Trips { get; }
            public string OverweightId { get; }

            internal Result(CargoFit.Verdict verdict, List<Trip> trips = null, string overweightId = null)
            {
                Verdict = verdict;
                Trips = trips?.AsReadOnly();
                OverweightId = overweightId;
            }
        }

        // Null trips mean no complete plan. An empty delivery has a valid empty plan.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> delivery,
            int places, long capacityGrams)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict);

            if (delivery == null) throw new ArgumentNullException(nameof(delivery));
            if (places <= 0) throw new ArgumentOutOfRangeException(nameof(places));
            if (capacityGrams <= 0) throw new ArgumentOutOfRangeException(nameof(capacityGrams));

            // Validate the entire manifest even if an earlier pallet cannot be lifted.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string overweight = null;
            foreach (var pallet in delivery)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id))
                    throw new ArgumentException("Pallet IDs must be nonblank and unique.", nameof(delivery));
                if (pallet.MassGrams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(delivery), "Pallet mass must be positive.");
                if (overweight == null && pallet.MassGrams > capacityGrams)
                    overweight = pallet.Id;
            }
            if (overweight != null)
                return new Result(verdict, overweightId: overweight);

            var trips = new List<Trip>();
            var ids = new List<string>();
            long mass = 0;
            foreach (var pallet in delivery)
            {
                // Compare against remaining capacity before adding, even at Int64.MaxValue.
                if (ids.Count == places || pallet.MassGrams > capacityGrams - mass)
                {
                    trips.Add(new Trip(ids, mass));
                    ids = new List<string>();
                    mass = 0;
                }
                ids.Add(pallet.Id);
                mass = checked(mass + pallet.MassGrams);
            }
            if (ids.Count > 0) trips.Add(new Trip(ids, mass));
            return new Result(verdict, trips);
        }
    }
}
