using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleChairLift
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
            public int Places { get; }

            internal Trip(List<string> ids, long massG)
            {
                PalletIds = ids.AsReadOnly();
                MassG = massG;
                Places = ids.Count;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Trip> Trips { get; }
            public Pallet? FirstImpossible { get; }

            internal Plan(List<Trip> trips, Pallet? firstImpossible)
            {
                Trips = trips.AsReadOnly();
                FirstImpossible = firstImpossible;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Queue order is the event order. Invalid data throws after the pallet gate.
        // A pallet heavier than the empty lift is infeasible, not invalid.
        public static (CargoFit.Verdict Status, Plan Result) Schedule(
            CargoFit.Feature? declared, long emptyLiftLimitG, int places,
            IReadOnlyList<Pallet> queue)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (emptyLiftLimitG <= 0) throw new ArgumentOutOfRangeException(nameof(emptyLiftLimitG));
            if (places <= 0) throw new ArgumentOutOfRangeException(nameof(places));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Pallet? blocked = null;
            foreach (var pallet in queue)
            {
                if (!ValidId(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique, trimmed pallet IDs.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Pallet mass must be positive.");
                if (blocked == null && pallet.MassG > emptyLiftLimitG)
                    blocked = pallet;
            }

            // Longest feasible prefix: remaining suffix can only get shorter.
            // Compare against remaining capacity so a mass sum never overflows.
            var trips = new List<Trip>();
            var tripIds = new List<string>();
            long mass = 0;
            foreach (var pallet in queue)
            {
                if (blocked.HasValue && pallet.Id == blocked.Value.Id)
                    break;
                if (tripIds.Count == places || pallet.MassG > emptyLiftLimitG - mass)
                {
                    trips.Add(new Trip(tripIds, mass));
                    tripIds = new List<string>();
                    mass = 0;
                }
                tripIds.Add(pallet.Id);
                mass = checked(mass + pallet.MassG);
            }
            if (tripIds.Count > 0) trips.Add(new Trip(tripIds, mass));
            return (status, new Plan(trips, blocked));
        }
    }
}
