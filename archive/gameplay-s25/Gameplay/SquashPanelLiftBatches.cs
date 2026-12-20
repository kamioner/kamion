using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashPanelLiftBatches
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly int Places;

            public Pallet(string id, long massG, int places = 1)
            {
                Id = id;
                MassG = massG;
                Places = places;
            }
        }

        public sealed class Batch
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassG { get; }
            public int Places { get; }

            internal Batch(List<string> ids, long massG, int places)
            {
                PalletIds = ids.AsReadOnly();
                MassG = massG;
                Places = places;
            }
        }

        // A blocked declaration has no batches. A valid queue yields the maximal
        // serviceable prefix and the first impossible ID (null on completion).
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Batch> Batches, string FirstImpossibleId)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long maxMassG, int maxPlaces)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (maxMassG <= 0) throw new ArgumentOutOfRangeException(nameof(maxMassG));
            if (maxPlaces <= 0) throw new ArgumentOutOfRangeException(nameof(maxPlaces));

            // Validate even the tail behind a possible obstruction.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id))
                    throw new ArgumentException("Pallet IDs must be nonblank and unique.", nameof(queue));
                if (pallet.MassG <= 0 || pallet.Places <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Mass and places must be positive.");
            }

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                var ids = new List<string>();
                long mass = 0;
                int places = 0;
                while (next < queue.Count)
                {
                    var pallet = queue[next];
                    // Compare remaining capacity before adding to avoid overflow.
                    if (pallet.MassG > maxMassG - mass || pallet.Places > maxPlaces - places)
                        break;

                    ids.Add(pallet.Id);
                    mass += pallet.MassG;
                    places += pallet.Places;
                    next++;
                }

                if (ids.Count == 0)
                    return (verdict, batches.AsReadOnly(), queue[next].Id);

                batches.Add(new Batch(ids, mass, places));
            }
            return (verdict, batches.AsReadOnly(), null);
        }
    }
}
