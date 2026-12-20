using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetStageLift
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

        public readonly struct Batch
        {
            public readonly IReadOnlyList<string> PalletIds;
            public readonly long MassG;

            internal Batch(List<string> ids, long massG)
            {
                PalletIds = ids.AsReadOnly();
                MassG = massG;
            }
        }

        // One slot per pallet. A blocked queue retains only its transportable prefix.
        // Null batches mean CargoFit prevented planning. Invalid inputs throw ArgumentException.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Batch> Batches, string FirstImpossibleId)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long capacityG, int slots)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            if (slots <= 0) throw new ArgumentOutOfRangeException(nameof(slots));

            // Validate even the tail behind an overweight pallet.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id))
                    throw new ArgumentException("Pallet IDs must be nonblank and unique.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Pallet mass must be positive.");
            }

            var batches = new List<Batch>();
            var ids = new List<string>();
            long massG = 0;
            string blocked = null;
            foreach (var pallet in queue)
            {
                if (pallet.MassG > capacityG)
                {
                    blocked = pallet.Id;
                    break;
                }

                // Compare with remaining capacity before adding to avoid overflow.
                if (ids.Count == slots || pallet.MassG > capacityG - massG)
                {
                    batches.Add(new Batch(ids, massG));
                    ids = new List<string>();
                    massG = 0;
                }
                ids.Add(pallet.Id);
                massG += pallet.MassG;
            }
            if (ids.Count > 0) batches.Add(new Batch(ids, massG));
            return (verdict, batches.AsReadOnly(), blocked);
        }
    }
}
