using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingLiftTrips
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

        public sealed class Trip
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassG { get; }

            internal Trip(List<string> ids, long massG)
            {
                PalletIds = ids.AsReadOnly();
                MassG = massG;
            }
        }

        public enum Status { BlockedByCargoFit, InvalidData, Overweight, Completed }

        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Trip> Trips, long? TotalMinutes)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long capacityG,
                int places, long loadedMinutes, long returnMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.BlockedByCargoFit, null, null);

            if (queue == null || capacityG <= 0 || places <= 0 || loadedMinutes <= 0 || returnMinutes < 0)
                return (fit, Status.InvalidData, null, null);

            // Validate the entire queue before deciding feasibility.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            bool overweight = false;
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id) || pallet.MassG <= 0)
                    return (fit, Status.InvalidData, null, null);
                overweight |= pallet.MassG > capacityG;
            }
            if (overweight)
                return (fit, Status.Overweight, null, null);

            var trips = new List<Trip>();
            long minutes = 0;
            int next = 0;
            while (next < queue.Count)
            {
                var ids = new List<string>();
                long mass = 0;
                while (next < queue.Count && ids.Count < places)
                {
                    var pallet = queue[next];
                    if (pallet.MassG > capacityG - mass) break;
                    mass += pallet.MassG;
                    ids.Add(pallet.Id);
                    next++;
                }

                try
                {
                    if (trips.Count > 0) minutes = checked(minutes + returnMinutes);
                    minutes = checked(minutes + loadedMinutes);
                }
                catch (OverflowException)
                {
                    return (fit, Status.InvalidData, null, null);
                }
                trips.Add(new Trip(ids, mass));
            }
            return (fit, Status.Completed, trips.AsReadOnly(), minutes);
        }
    }
}
