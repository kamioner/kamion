using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetSequence
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string HallId;

            public Pallet(string id, string hallId)
            {
                Id = id;
                HallId = hallId;
            }
        }

        public sealed class Stop
        {
            public string HallId { get; }
            public IReadOnlyList<string> DeliveredIds { get; }
            public IReadOnlyList<string> MovedIds { get; }
            public int MoveCount => MovedIds.Count;

            internal Stop(string hallId, List<string> delivered, List<string> moved)
            {
                HallId = hallId;
                DeliveredIds = delivered.AsReadOnly();
                MovedIds = moved.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public Status Status { get; }
            public IReadOnlyList<Stop> Stops { get; }
            public long TotalMoves { get; }

            internal Result(Status status, List<Stop> stops = null, long totalMoves = 0)
            {
                Status = status;
                Stops = stops == null ? (IReadOnlyList<Stop>)Array.Empty<Stop>() : stops.AsReadOnly();
                TotalMoves = totalMoves;
            }
        }

        // Each hall is a required delivery. The first pallet is nearest the door.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> row,
            IReadOnlyList<string> halls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (row == null || halls == null || halls.Count == 0) return new Result(Status.InvalidData);

            var deepest = new Dictionary<string, LinkedListNode<Pallet>>(StringComparer.Ordinal);
            foreach (string hall in halls)
            {
                if (string.IsNullOrWhiteSpace(hall) || deepest.ContainsKey(hall))
                    return new Result(Status.InvalidData);
                deepest.Add(hall, null);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new LinkedList<Pallet>();
            foreach (var pallet in row)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.HallId) || !deepest.ContainsKey(pallet.HallId))
                    return new Result(Status.InvalidData);
                deepest[pallet.HallId] = remaining.AddLast(pallet);
            }
            if (deepest.ContainsValue(null)) return new Result(Status.Infeasible);

            var stops = new List<Stop>();
            long total = 0;
            foreach (string hall in halls)
            {
                var delivered = new List<string>();
                var moved = new List<string>();
                // Leaving foreign nodes in place models restoring the original door order.
                var end = deepest[hall].Next;
                for (var node = remaining.First; node != end;)
                {
                    var next = node.Next;
                    if (node.Value.HallId == hall)
                    {
                        delivered.Add(node.Value.Id);
                        remaining.Remove(node);
                    }
                    else moved.Add(node.Value.Id);
                    node = next;
                }
                // At most row.Count * halls.Count, a product of two nonnegative Int32s.
                total = checked(total + moved.Count);
                stops.Add(new Stop(hall, delivered, moved));
            }
            return new Result(Status.Ready, stops, total);
        }
    }
}
