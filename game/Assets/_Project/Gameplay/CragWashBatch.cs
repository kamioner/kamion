using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragWashBatch
    {
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Planned }

        public readonly struct Batch
        {
            public readonly string ProgramId;
            public readonly IReadOnlyList<(string RequestId, int Quantity)> Contents;
            public readonly int Free;

            internal Batch(string programId, List<(string, int)> contents, int free)
            {
                ProgramId = programId;
                Contents = contents.AsReadOnly();
                Free = free;
            }
        }

        private sealed class QueueData
        {
            internal readonly int Capacity;
            internal readonly List<(string Id, int Quantity)> Requests = new List<(string, int)>();
            internal long Total;

            internal QueueData(int capacity) => Capacity = capacity;
        }

        // Input order defines FIFO. An omitted contract limit allows any number of batches.
        public static (CargoFit.Verdict Verdict, Outcome Status, IEnumerable<Batch> Batches) Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int Capacity)> programs,
            IReadOnlyList<(string Id, string ProgramId, int Quantity)> requests,
            long maxBatches = long.MaxValue)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.CargoBlocked, null);
            if (programs == null || requests == null || maxBatches < 0)
                return (verdict, Outcome.InvalidData, null);

            var queues = new SortedDictionary<string, QueueData>(StringComparer.Ordinal);
            foreach (var program in programs)
            {
                if (string.IsNullOrWhiteSpace(program.Id) || program.Capacity <= 0 ||
                    queues.ContainsKey(program.Id))
                    return (verdict, Outcome.InvalidData, null);
                queues.Add(program.Id, new QueueData(program.Capacity));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var request in requests)
            {
                if (string.IsNullOrWhiteSpace(request.Id) || !ids.Add(request.Id) ||
                    request.Quantity <= 0 || string.IsNullOrWhiteSpace(request.ProgramId) ||
                    !queues.TryGetValue(request.ProgramId, out var queue))
                    return (verdict, Outcome.InvalidData, null);

                queue.Requests.Add((request.Id, request.Quantity));
                // Both request count and quantity are bounded by Int32.MaxValue.
                queue.Total = checked(queue.Total + request.Quantity);
            }

            foreach (var queue in queues.Values)
            {
                if (queue.Total == 0) continue;
                long needed = 1 + (queue.Total - 1) / queue.Capacity;
                if (needed > maxBatches) return (verdict, Outcome.Infeasible, null);
                maxBatches -= needed;
            }
            return (verdict, Outcome.Planned, Split(queues));
        }

        private static IEnumerable<Batch> Split(SortedDictionary<string, QueueData> queues)
        {
            foreach (var pair in queues)
            {
                int capacity = pair.Value.Capacity;
                int free = capacity;
                var contents = new List<(string, int)>();
                foreach (var request in pair.Value.Requests)
                {
                    int remaining = request.Quantity;
                    while (remaining > 0)
                    {
                        int take = Math.Min(remaining, free);
                        contents.Add((request.Id, take));
                        remaining -= take;
                        free -= take;
                        if (free != 0) continue;

                        yield return new Batch(pair.Key, contents, 0);
                        contents = new List<(string, int)>();
                        free = capacity;
                    }
                }
                if (free < capacity) yield return new Batch(pair.Key, contents, free);
            }
        }
    }
}
