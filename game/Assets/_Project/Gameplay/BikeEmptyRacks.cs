using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeEmptyRacks
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Batch
        {
            public readonly string GroupId;
            public readonly long Count;
            public readonly long StackLimit;

            public Batch(string groupId, long count, long stackLimit)
            {
                GroupId = groupId;
                Count = count;
                StackLimit = stackLimit;
            }
        }

        // Only Success and NoSolution carry a calculated pallet requirement.
        public static (Status State, long? RequiredSpaces, long? Shortage) Calculate(
            CargoFit.Feature? declared, IEnumerable<Batch> batches, long freeSpaces)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (batches == null || freeSpaces < 0)
                return (Status.InvalidInput, null, null);

            var groups = new Dictionary<string, Batch>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.GroupId) || batch.Count < 0 || batch.StackLimit <= 0)
                    return (Status.InvalidInput, null, null);

                var total = batch.Count;
                if (groups.TryGetValue(batch.GroupId, out var previous))
                {
                    if (previous.StackLimit != batch.StackLimit || total > long.MaxValue - previous.Count)
                        return (Status.InvalidInput, null, null);
                    total += previous.Count;
                }
                groups[batch.GroupId] = new Batch(batch.GroupId, total, batch.StackLimit);
            }

            long required = 0;
            foreach (var group in groups.Values)
            {
                // Round up once per group without adding the limit to the count.
                long stacks = group.Count == 0 ? 0 : 1 + (group.Count - 1) / group.StackLimit;
                if (stacks > long.MaxValue - required)
                    return (Status.InvalidInput, null, null);
                required += stacks;
            }

            long shortage = Math.Max(0L, required - freeSpaces);
            return (shortage == 0 ? Status.Success : Status.NoSolution, required, shortage);
        }
    }
}
