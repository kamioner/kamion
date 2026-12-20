using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassRiserLiftBatches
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

        public enum Outcome { InvalidData, Complete, Impossible }

        // A blocked lift retains only the feasible queue prefix.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Batch> Batches,
            string FirstImpossibleId) Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue,
                long capacityG, int slots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null, null);

            if (queue == null || capacityG <= 0 || slots <= 0)
                return (fit, Outcome.InvalidData, null, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id) || pallet.MassG <= 0)
                    return (fit, Outcome.InvalidData, null, null);

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                var ids = new List<string>();
                long massG = 0;
                while (next < queue.Count && ids.Count < slots)
                {
                    var pallet = queue[next];
                    if (pallet.MassG > capacityG - massG) break;
                    ids.Add(pallet.Id);
                    massG += pallet.MassG;
                    next++;
                }

                if (ids.Count == 0)
                    return (fit, Outcome.Impossible, batches.AsReadOnly(), queue[next].Id);

                batches.Add(new Batch(ids, massG));
            }

            return (fit, Outcome.Complete, batches.AsReadOnly(), null);
        }
    }
}
