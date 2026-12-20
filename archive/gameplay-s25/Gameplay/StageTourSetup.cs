using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourSetup
    {
        public enum Status { Unknown, Incompatible, InvalidData, Ready, Late }
        public enum Error { None, InvalidWindow, InvalidTask, DuplicateId, UnknownPredecessor, Cycle, Overflow }

        public readonly struct Task
        {
            public readonly string Id;
            public readonly long Duration;
            public readonly IReadOnlyList<string> Predecessors;

            public Task(string id, long duration, params string[] predecessors)
            {
                Id = id;
                Duration = duration;
                Predecessors = predecessors;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly Error Problem;
            public readonly IReadOnlyDictionary<string, long> Ends;
            public readonly long? ReadyAt;
            // Dodatnia wartość oznacza zapas, ujemna spóźnienie.
            public readonly long? Margin;

            internal Result(Status state, Error problem = Error.None,
                SortedDictionary<string, long> ends = null, long? readyAt = null, long? margin = null)
            {
                State = state;
                Problem = problem;
                Ends = ends;
                ReadyAt = readyAt;
                Margin = margin;
            }
        }

        private sealed class Node
        {
            public readonly Task Work;
            public readonly List<Node> Successors = new List<Node>();
            public int Remaining;
            public long Start;

            public Node(Task work, long unload)
            {
                Work = work;
                Remaining = work.Predecessors.Count;
                Start = unload;
            }
        }

        private static Result Invalid(Error error) => new Result(Status.InvalidData, error);

        // Minuty od wspólnej epoki. Koniec montażu dokładnie na próbę jest dopuszczalny.
        public static Result Plan(CargoFit.Feature? declared, long unload, long rehearsal, IReadOnlyList<Task> tasks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (unload < 0 || rehearsal < unload) return Invalid(Error.InvalidWindow);
            if (tasks == null || tasks.Count == 0) return Invalid(Error.InvalidTask);

            var nodes = new SortedDictionary<string, Node>(StringComparer.Ordinal);
            foreach (var task in tasks)
            {
                if (string.IsNullOrWhiteSpace(task.Id) || task.Duration < 0 || task.Predecessors == null)
                    return Invalid(Error.InvalidTask);
                if (nodes.ContainsKey(task.Id)) return Invalid(Error.DuplicateId);
                nodes.Add(task.Id, new Node(task, unload));
            }

            var available = new Queue<Node>();
            foreach (var node in nodes.Values)
            {
                if (node.Remaining == 0) available.Enqueue(node);
                foreach (string id in node.Work.Predecessors)
                {
                    if (string.IsNullOrWhiteSpace(id)) return Invalid(Error.InvalidTask);
                    if (!nodes.TryGetValue(id, out var previous)) return Invalid(Error.UnknownPredecessor);
                    previous.Successors.Add(node);
                }
            }

            var ends = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long readyAt = unload;
            while (available.Count > 0)
            {
                var node = available.Dequeue();
                if (node.Work.Duration > long.MaxValue - node.Start) return Invalid(Error.Overflow);
                long end = node.Start + node.Work.Duration;
                ends.Add(node.Work.Id, end);
                readyAt = Math.Max(readyAt, end);
                foreach (var next in node.Successors)
                {
                    next.Start = Math.Max(next.Start, end);
                    if (--next.Remaining == 0) available.Enqueue(next);
                }
            }

            if (ends.Count != nodes.Count) return Invalid(Error.Cycle);
            return new Result(readyAt <= rehearsal ? Status.Ready : Status.Late,
                Error.None, ends, readyAt, rehearsal - readyAt);
        }
    }
}
