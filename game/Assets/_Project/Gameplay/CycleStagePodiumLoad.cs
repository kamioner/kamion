using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStagePodiumLoad
    {
        public sealed class Job
        {
            public readonly string Id;
            public readonly long EarliestMinute;
            public readonly long DurationMinutes;
            public readonly IReadOnlyList<string> Predecessors;

            public Job(string id, long earliestMinute, long durationMinutes, params string[] predecessors)
            {
                Id = id;
                EarliestMinute = earliestMinute;
                DurationMinutes = durationMinutes;
                Predecessors = predecessors;
            }
        }

        public enum Outcome { Ready, InvalidData, Infeasible, UnknownCargo }

        private sealed class Node
        {
            public readonly Job Job;
            public readonly List<Node> Successors = new List<Node>();
            public int Remaining;
            public long Finish;
            public Node CriticalParent;

            public Node(Job job)
            {
                Job = job;
                Remaining = job.Predecessors.Count;
            }

            public bool EndsLaterThan(Node other) =>
                other == null || Finish > other.Finish ||
                (Finish == other.Finish && string.CompareOrdinal(Job.Id, other.Job.Id) < 0);
        }

        // Times are absolute simulation minutes. A null ready time means no plan.
        public static (CargoFit.Verdict Fit, Outcome Status, long? ReadyMinute, IReadOnlyList<string> CriticalChain)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Job> jobs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<string>();
            if (fit == CargoFit.Verdict.Unknown)
                return (fit, Outcome.UnknownCargo, null, empty);
            if (fit == CargoFit.Verdict.Incompatible)
                return (fit, Outcome.Infeasible, null, empty);

            var invalid = (fit, Outcome.InvalidData, (long?)null, (IReadOnlyList<string>)empty);
            if (jobs == null || jobs.Count == 0) return invalid;

            var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
            foreach (var job in jobs)
            {
                if (job == null || string.IsNullOrWhiteSpace(job.Id) || job.EarliestMinute < 0 ||
                    job.DurationMinutes <= 0 || job.Predecessors == null || nodes.ContainsKey(job.Id))
                    return invalid;
                nodes.Add(job.Id, new Node(job));
            }

            var available = new Queue<Node>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var node in nodes.Values)
            {
                seen.Clear();
                foreach (var id in node.Job.Predecessors)
                {
                    if (id == null || !seen.Add(id) || !nodes.TryGetValue(id, out var parent))
                        return invalid;
                    parent.Successors.Add(node);
                }
                if (node.Remaining == 0) available.Enqueue(node);
            }

            Node last = null;
            int completed = 0;
            while (available.Count > 0)
            {
                var node = available.Dequeue();
                long start = node.Job.EarliestMinute;
                if (node.CriticalParent != null) start = node.CriticalParent.Finish;
                if (start > long.MaxValue - node.Job.DurationMinutes) return invalid;
                node.Finish = start + node.Job.DurationMinutes;
                completed++;
                if (node.EndsLaterThan(last)) last = node;

                foreach (var next in node.Successors)
                {
                    // A gap before release breaks the chain. Equality keeps it continuous.
                    if (node.Finish >= next.Job.EarliestMinute && node.EndsLaterThan(next.CriticalParent))
                        next.CriticalParent = node;
                    if (--next.Remaining == 0) available.Enqueue(next);
                }
            }

            // Positive durations make every dependency cycle infeasible.
            if (completed != nodes.Count) return (fit, Outcome.Infeasible, null, empty);

            var chain = new List<string>();
            for (var node = last; node != null; node = node.CriticalParent)
                chain.Add(node.Job.Id);
            chain.Reverse();
            return (fit, Outcome.Ready, last.Finish, chain.AsReadOnly());
        }
    }
}
