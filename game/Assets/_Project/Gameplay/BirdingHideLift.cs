using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingHideLift
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassGrams;

            public Pallet(string id, long massGrams)
            {
                Id = id;
                MassGrams = massGrams;
            }
        }

        public sealed class Batch
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassGrams { get; }

            internal Batch(List<string> ids, long massGrams)
            {
                PalletIds = ids.AsReadOnly();
                MassGrams = massGrams;
            }
        }

        // Null batches mean CargoFit blocked planning. An oversized pallet ends
        // the plan at the feasible prefix. Invalid data anywhere raises an exception.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Batch> Batches, string FirstImpossibleId)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long maxGrams, int slots)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (maxGrams <= 0) throw new ArgumentOutOfRangeException(nameof(maxGrams));
            if (slots <= 0) throw new ArgumentOutOfRangeException(nameof(slots));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id))
                    throw new ArgumentException("Expected unique nonblank pallet IDs.", nameof(queue));
                if (pallet.MassGrams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Pallet mass must be positive.");
            }

            var batches = new List<Batch>();
            var ids = new List<string>();
            long mass = 0;
            string impossible = null;
            foreach (var pallet in queue)
            {
                if (pallet.MassGrams > maxGrams)
                {
                    impossible = pallet.Id;
                    break;
                }

                // Compare with remaining capacity before adding, even at long.MaxValue.
                if (ids.Count == slots || pallet.MassGrams > maxGrams - mass)
                {
                    batches.Add(new Batch(ids, mass));
                    ids = new List<string>();
                    mass = 0;
                }
                ids.Add(pallet.Id);
                mass += pallet.MassGrams;
            }
            if (ids.Count > 0) batches.Add(new Batch(ids, mass));
            return (verdict, batches.AsReadOnly(), impossible);
        }
    }
}
