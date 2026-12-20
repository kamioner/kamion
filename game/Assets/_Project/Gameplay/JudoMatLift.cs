using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoMatLift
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

        public sealed class Batch
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long MassG { get; }

            internal Batch(List<string> ids, long massG)
            {
                PalletIds = ids.AsReadOnly();
                MassG = massG;
            }
        }

        public enum Outcome { InvalidData, Complete, Blocked }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<Batch> Batches { get; }
            public string FirstImpossibleId { get; }

            internal Result(Outcome status, IReadOnlyList<Batch> batches, string blockedId = null)
            {
                Status = status;
                Batches = batches;
                FirstImpossibleId = blockedId;
            }
        }

        // Each pallet takes one slot. A blocked plan contains only the feasible prefix.
        public static (CargoFit.Verdict Verdict, Result Plan) PlanTrips(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> queue, long capacityG, int slots)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (capacityG <= 0 || slots <= 0 || !IsValid(queue))
                return (verdict, new Result(Outcome.InvalidData, Array.Empty<Batch>()));

            var batches = new List<Batch>();
            int next = 0;
            while (next < queue.Count)
            {
                if (queue[next].MassG > capacityG)
                    return (verdict, new Result(Outcome.Blocked, batches.AsReadOnly(), queue[next].Id));

                var ids = new List<string>();
                long massG = 0;
                while (next < queue.Count && ids.Count < slots)
                {
                    var pallet = queue[next];
                    // Compare against remaining capacity before adding to avoid overflow.
                    if (pallet.MassG > capacityG - massG)
                        break;

                    ids.Add(pallet.Id);
                    massG += pallet.MassG;
                    next++;
                }
                batches.Add(new Batch(ids, massG));
            }
            return (verdict, new Result(Outcome.Complete, batches.AsReadOnly()));
        }

        private static bool IsValid(IReadOnlyList<Pallet> queue)
        {
            if (queue == null)
                return false;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id) || pallet.MassG <= 0)
                    return false;
            }
            return true;
        }
    }
}
