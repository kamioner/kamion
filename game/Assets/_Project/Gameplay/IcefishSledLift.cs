using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishSledLift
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

        // A blocked fit has no batches. Otherwise return the maximal loadable
        // prefix and the first overweight ID (null when the queue is complete).
        public static (CargoFit.Verdict Fit, IReadOnlyList<Batch> Batches, string FirstImpossibleId)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long maxMassG, int slots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (maxMassG <= 0) throw new ArgumentOutOfRangeException(nameof(maxMassG));
            if (slots <= 0) throw new ArgumentOutOfRangeException(nameof(slots));

            // Validate even the suffix behind an impossible pallet.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id))
                    throw new ArgumentException("Expected unique, nonblank pallet IDs.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Pallet mass must be positive.");
            }

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                if (queue[next].MassG > maxMassG)
                    return (fit, batches.AsReadOnly(), queue[next].Id);

                var ids = new List<string>();
                long massG = 0;
                while (next < queue.Count && ids.Count < slots)
                {
                    var pallet = queue[next];
                    if (pallet.MassG > maxMassG - massG) break;
                    ids.Add(pallet.Id);
                    massG += pallet.MassG;
                    next++;
                }
                batches.Add(new Batch(ids, massG));
            }
            return (fit, batches.AsReadOnly(), null);
        }
    }
}
