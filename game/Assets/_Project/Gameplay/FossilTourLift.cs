using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourLift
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

        public sealed class Plan
        {
            public IReadOnlyList<IReadOnlyList<Pallet>> Trips { get; }
            public Pallet? FirstImpossible { get; }

            internal Plan(List<IReadOnlyList<Pallet>> trips, Pallet? firstImpossible)
            {
                Trips = trips.AsReadOnly();
                FirstImpossible = firstImpossible;
            }
        }

        // A blocked queue yields its feasible prefix. Invalid data anywhere raises
        // ArgumentException. Only a compatible declaration produces a plan.
        public static (CargoFit.Verdict Status, Plan Result) Schedule(
            CargoFit.Feature? declared, long capacityG, long cartG, int slots,
            IReadOnlyList<Pallet> queue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            if (cartG < 0) throw new ArgumentOutOfRangeException(nameof(cartG));
            if (slots <= 0) throw new ArgumentOutOfRangeException(nameof(slots));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var trips = new List<IReadOnlyList<Pallet>>();
            var trip = new List<Pallet>();
            Pallet? blocked = null;
            long payloadG = capacityG - cartG;
            long remainingG = payloadG;

            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique, nonblank pallet IDs.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Pallet mass must be positive.");

                if (blocked.HasValue) continue;
                if (pallet.MassG > payloadG)
                {
                    blocked = pallet;
                    continue;
                }

                // Compare against remaining capacity to avoid overflowing a mass sum.
                if (trip.Count == slots || pallet.MassG > remainingG)
                {
                    trips.Add(trip.AsReadOnly());
                    trip = new List<Pallet>();
                    remainingG = payloadG;
                }
                trip.Add(pallet);
                remainingG -= pallet.MassG;
            }

            if (trip.Count > 0) trips.Add(trip.AsReadOnly());
            return (fit.Status, new Plan(trips, blocked));
        }
    }
}
