using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfShuttle
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Planned }

        // A missing outcome means CargoFit blocked planning. Only a plan has trips.
        public static (CargoFit.Verdict Verdict, Outcome? Status, IReadOnlyList<IReadOnlyList<string>> Trips)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long maxMassG, int slots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);
            if (queue == null || maxMassG <= 0 || slots <= 0)
                return (fit.Status, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool overweight = false;
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) || pallet.MassG <= 0)
                    return (fit.Status, Outcome.InvalidData, null);
                if (pallet.MassG > maxMassG) overweight = true;
            }
            if (overweight) return (fit.Status, Outcome.Infeasible, null);

            // Taking the longest feasible prefix can only shorten the remaining
            // trips of any optimal partition, since all masses are positive.
            var trips = new List<IReadOnlyList<string>>();
            var trip = new List<string>();
            long remainingG = maxMassG;
            foreach (var pallet in queue)
            {
                if (trip.Count == slots || pallet.MassG > remainingG)
                {
                    trips.Add(trip.AsReadOnly());
                    trip = new List<string>();
                    remainingG = maxMassG;
                }
                trip.Add(pallet.Id);
                remainingG -= pallet.MassG;
            }
            if (trip.Count > 0) trips.Add(trip.AsReadOnly());
            return (fit.Status, Outcome.Planned, trips.AsReadOnly());
        }
    }
}
