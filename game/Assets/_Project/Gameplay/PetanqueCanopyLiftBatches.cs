using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueCanopyLiftBatches
    {
        public readonly struct Batch
        {
            // Zero-based range in the original queue.
            public readonly int Start;
            public readonly int Count;
            public readonly long MassG;

            internal Batch(int start, int count, long massG)
            {
                Start = start;
                Count = count;
                MassG = massG;
            }
        }

        // Invalid input throws. A blocked queue returns only its loadable prefix.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Batch> Batches, string BlockedId) Plan(
            CargoFit.Feature? declared, long capacityG, int places,
            IReadOnlyList<(string Id, long MassG)> queue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            if (places <= 0) throw new ArgumentOutOfRangeException(nameof(places));
            if (queue == null) throw new ArgumentNullException(nameof(queue));

            // Validate even the tail after a possible obstruction.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique, nonblank pallet IDs.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Expected positive pallet mass.");
            }

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                int start = next;
                long mass = 0;
                while (next < queue.Count && next - start < places &&
                       queue[next].MassG <= capacityG - mass)
                {
                    mass += queue[next].MassG;
                    next++;
                }

                if (next == start)
                    return (fit.Status, batches.AsReadOnly(), queue[next].Id);

                batches.Add(new Batch(start, next - start, mass));
            }
            return (fit.Status, batches.AsReadOnly(), null);
        }
    }
}
