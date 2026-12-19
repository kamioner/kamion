using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilPickup
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long NetG;
            public readonly long TareG;

            public Crate(string id, long netG, long tareG)
            {
                Id = id;
                NetG = netG;
                TareG = tareG;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> TakenIds { get; }
            public IReadOnlyList<string> RemainingIds { get; }
            public long GrossG { get; }

            internal Result(List<string> taken, List<string> remaining, long grossG)
            {
                TakenIds = taken.AsReadOnly();
                RemainingIds = remaining.AsReadOnly();
                GrossG = grossG;
            }
        }

        // Only a compatible vehicle gets a result. An empty prefix is a valid result.
        public static (CargoFit.Verdict Verdict, Result Pickup) Plan(
            IReadOnlyList<Crate> queue, int slots, long capacityG, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (slots < 0) throw new ArgumentOutOfRangeException(nameof(slots));
            if (capacityG < 0) throw new ArgumentOutOfRangeException(nameof(capacityG));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var taken = new List<string>();
            var remaining = new List<string>();
            long grossG = 0;
            foreach (var crate in queue)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id))
                    throw new ArgumentException("Crate IDs must be nonblank and unique.", nameof(queue));
                if (crate.NetG <= 0 || crate.TareG < 0 || crate.NetG > long.MaxValue - crate.TareG)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Invalid crate mass.");

                // Validate the entire tail even after the first crate that cannot fit.
                long massG = crate.NetG + crate.TareG;
                if (remaining.Count != 0 || taken.Count == slots || massG > capacityG - grossG)
                {
                    remaining.Add(crate.Id);
                    continue;
                }

                taken.Add(crate.Id);
                grossG += massG;
            }

            return (verdict, new Result(taken, remaining, grossG));
        }
    }
}
