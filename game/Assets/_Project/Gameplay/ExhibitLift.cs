using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitLift
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Trip
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassKg { get; }

            internal Trip(List<string> ids, long massKg)
            {
                PalletIds = ids.AsReadOnly();
                MassKg = massKg;
            }
        }

        // Each pallet takes one slot. An empty queue needs no trips.
        public static (Status Status, IReadOnlyList<Trip> Trips) Plan(
            CargoFit.Feature? declared, IReadOnlyList<(string Id, long MassKg)> queue,
            long maxKg, int slots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, Array.Empty<Trip>());
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, Array.Empty<Trip>());
            if (queue == null || maxKg <= 0 || slots <= 0)
                return (Status.InvalidInput, Array.Empty<Trip>());

            // Validate the full input before reporting an infeasible plan.
            bool overweight = false;
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.MassKg < 0)
                    return (Status.InvalidInput, Array.Empty<Trip>());
                overweight |= pallet.MassKg > maxKg;
            }
            if (overweight)
                return (Status.NoSolution, Array.Empty<Trip>());

            var trips = new List<Trip>();
            var ids = new List<string>();
            long massKg = 0;
            foreach (var pallet in queue)
            {
                // Compare remaining capacity before adding, even at long.MaxValue.
                if (ids.Count == slots || pallet.MassKg > maxKg - massKg)
                {
                    trips.Add(new Trip(ids, massKg));
                    ids = new List<string>();
                    massKg = 0;
                }
                ids.Add(pallet.Id);
                massKg = checked(massKg + pallet.MassKg);
            }
            if (ids.Count > 0)
                trips.Add(new Trip(ids, massKg));
            return (Status.Success, trips.AsReadOnly());
        }
    }
}
