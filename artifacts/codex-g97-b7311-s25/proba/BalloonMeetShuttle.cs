using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetShuttle
    {
        public readonly struct Pallet
        {
            public string Id { get; }
            public long MassG { get; }

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public sealed class Trip
        {
            public IReadOnlyList<Pallet> Pallets { get; }
            public long MassG { get; }

            internal Trip(List<Pallet> pallets, long massG)
            {
                Pallets = pallets.AsReadOnly();
                MassG = massG;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Planned }

        // A missing outcome means CargoFit blocked planning. Only Planned has trips.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Trip> Trips) Plan(
            IReadOnlyList<Pallet> queue, int slots, long limitG, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);
            if (queue == null || slots <= 0 || limitG <= 0)
                return (fit, Outcome.InvalidData, null);

            // Validate the entire queue even if an earlier pallet cannot travel.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool overweight = false;
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.Id.Trim() != pallet.Id ||
                    !ids.Add(pallet.Id) || pallet.MassG <= 0)
                    return (fit, Outcome.InvalidData, null);
                overweight |= pallet.MassG > limitG;
            }
            if (overweight)
                return (fit, Outcome.Infeasible, null);

            var trips = new List<Trip>();
            var load = new List<Pallet>();
            long massG = 0;
            foreach (var pallet in queue)
            {
                if (load.Count == slots || pallet.MassG > limitG - massG)
                {
                    trips.Add(new Trip(load, massG));
                    load = new List<Pallet>();
                    massG = 0;
                }
                load.Add(pallet);
                massG = checked(massG + pallet.MassG);
            }
            if (load.Count > 0)
                trips.Add(new Trip(load, massG));
            return (fit, Outcome.Planned, trips.AsReadOnly());
        }
    }
}
