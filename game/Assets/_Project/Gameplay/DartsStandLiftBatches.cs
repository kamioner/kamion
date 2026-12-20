using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsStandLiftBatches
    {
        public readonly struct Batch
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassGrams { get; }

            internal Batch(List<string> ids, long massGrams)
            {
                PalletIds = ids.AsReadOnly();
                MassGrams = massGrams;
            }
        }

        // Each pallet takes one place. A blocked plan includes only the loadable prefix.
        // Null batches mean no calculation. Invalid compatible input throws ArgumentException.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Batch> Batches, string FirstImpossibleId)
            Plan(IReadOnlyList<(string Id, long MassGrams)> queue, long capacityGrams,
                int places, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (capacityGrams <= 0) throw new ArgumentOutOfRangeException(nameof(capacityGrams));
            if (places <= 0) throw new ArgumentOutOfRangeException(nameof(places));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id))
                    throw new ArgumentException("Expected unique nonblank pallet IDs.", nameof(queue));
                if (pallet.MassGrams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Pallet mass must be positive.");
            }

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                var ids = new List<string>();
                long mass = 0;
                while (next < queue.Count && ids.Count < places)
                {
                    var pallet = queue[next];
                    if (pallet.MassGrams > capacityGrams - mass) break;
                    ids.Add(pallet.Id);
                    mass += pallet.MassGrams;
                    next++;
                }

                if (ids.Count == 0) return (verdict, batches.AsReadOnly(), queue[next].Id);
                batches.Add(new Batch(ids, mass));
            }
            return (verdict, batches.AsReadOnly(), null);
        }
    }
}
