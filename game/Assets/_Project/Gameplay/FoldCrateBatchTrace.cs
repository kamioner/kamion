using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateBatchTrace
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string ProgramId;
            public readonly long Count;

            public Batch(string id, string programId, long count)
            {
                Id = id;
                ProgramId = programId;
                Count = count;
            }
        }

        public sealed class Cycle
        {
            public string ProgramId { get; }
            public IReadOnlyList<Batch> Parts { get; }
            public long FreeSlots { get; }

            internal Cycle(string programId, List<Batch> parts, long freeSlots)
            {
                ProgramId = programId;
                Parts = parts.AsReadOnly();
                FreeSlots = freeSlots;
            }
        }

        // Invalid data throws before returning a plan. Only Compatible supplies cycles.
        public static (CargoFit.Verdict Status, IEnumerable<Cycle> Cycles) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Batch> queue, long capacity)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var snapshot = new Batch[queue.Count];
            long total = 0;
            for (int i = 0; i < snapshot.Length; i++)
            {
                Batch batch = queue[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || string.IsNullOrWhiteSpace(batch.ProgramId))
                    throw new ArgumentException("Batch and program IDs are required.", nameof(queue));
                if (!ids.Add(batch.Id))
                    throw new ArgumentException("Duplicate batch ID.", nameof(queue));
                if (batch.Count <= 0) throw new ArgumentOutOfRangeException(nameof(queue));
                total = checked(total + batch.Count);
                snapshot[i] = batch;
            }
            return (status, Split(snapshot, capacity));
        }

        private static IEnumerable<Cycle> Split(Batch[] queue, long capacity)
        {
            var parts = new List<Batch>();
            long free = capacity;
            foreach (Batch batch in queue)
            {
                if (parts.Count > 0 && parts[0].ProgramId != batch.ProgramId)
                {
                    yield return new Cycle(parts[0].ProgramId, parts, free);
                    parts = new List<Batch>();
                    free = capacity;
                }

                long remaining = batch.Count;
                while (remaining > 0)
                {
                    long count = Math.Min(remaining, free);
                    parts.Add(new Batch(batch.Id, batch.ProgramId, count));
                    remaining -= count;
                    free -= count;
                    if (free == 0)
                    {
                        yield return new Cycle(batch.ProgramId, parts, 0);
                        parts = new List<Batch>();
                        free = capacity;
                    }
                }
            }
            if (parts.Count > 0) yield return new Cycle(parts[0].ProgramId, parts, free);
        }
    }
}
