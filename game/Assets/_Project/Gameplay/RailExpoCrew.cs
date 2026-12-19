using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoCrew
    {
        public sealed class Job
        {
            public readonly string Id;
            public readonly long DurationMinutes;
            public readonly IReadOnlyList<string> Requires;

            public Job(string id, long durationMinutes, params string[] requires)
            {
                Id = id;
                DurationMinutes = durationMinutes;
                Requires = requires;
            }
        }

        public enum Outcome { Scheduled, InvalidData, Cycle }

        public sealed class Schedule
        {
            public readonly IReadOnlyList<(string Id, long Minute)> Finishes;
            public readonly IReadOnlyList<string> CriticalPath;
            public readonly long ReadyMinute;
            public readonly long LateMinutes;

            internal Schedule(List<(string Id, long Minute)> finishes, List<string> path, long opening)
            {
                Finishes = finishes.AsReadOnly();
                CriticalPath = path.AsReadOnly();
                ReadyMinute = finishes[finishes.Count - 1].Minute;
                LateMinutes = Math.Max(0L, ReadyMinute - opening);
            }
        }

        private sealed class Node
        {
            public readonly Job Job;
            public readonly List<Node> Next = new List<Node>();
            public int Remaining;
            public Node Previous;
            public long Finish;

            public Node(Job job)
            {
                Job = job;
                Remaining = job.Requires.Count;
            }

            // Latest finish controls the start. Resolve ties locally, including at the hall exit.
            public bool ControlsOver(Node other) =>
                other == null || Finish > other.Finish ||
                (Finish == other.Finish && string.CompareOrdinal(Job.Id, other.Job.Id) < 0);
        }

        // All jobs are required. Roots can start at startMinute, even if opening has passed.
        public static (CargoFit.Verdict Fit, Outcome? Status, Schedule Result) Plan(
            CargoFit.Feature? declared, long startMinute, long openingMinute, IReadOnlyList<Job> jobs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            var invalid = (fit, (Outcome?)Outcome.InvalidData, (Schedule)null);
            if (startMinute < 0 || openingMinute < 0 || jobs == null || jobs.Count == 0)
                return invalid;

            var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
            foreach (var job in jobs)
            {
                if (job == null || string.IsNullOrWhiteSpace(job.Id) || job.DurationMinutes <= 0 ||
                    job.Requires == null || nodes.ContainsKey(job.Id))
                    return invalid;
                nodes.Add(job.Id, new Node(job));
            }

            var ready = new Queue<Node>();
            foreach (var node in nodes.Values)
            {
                if (node.Remaining == 0)
                    ready.Enqueue(node);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in node.Job.Requires)
                {
                    if (id == null || !seen.Add(id) || !nodes.TryGetValue(id, out var parent))
                        return invalid;
                    parent.Next.Add(node);
                }
            }

            var finishes = new List<(string Id, long Minute)>();
            Node last = null;
            while (ready.Count > 0)
            {
                var node = ready.Dequeue();
                long start = node.Previous?.Finish ?? startMinute;
                if (node.Job.DurationMinutes > long.MaxValue - start)
                    return invalid;
                node.Finish = start + node.Job.DurationMinutes;
                finishes.Add((node.Job.Id, node.Finish));
                if (node.ControlsOver(last))
                    last = node;

                foreach (var child in node.Next)
                {
                    if (node.ControlsOver(child.Previous))
                        child.Previous = node;
                    if (--child.Remaining == 0)
                        ready.Enqueue(child);
                }
            }

            if (finishes.Count != nodes.Count)
                return (fit, Outcome.Cycle, null);

            finishes.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.Id, b.Id));
            var path = new List<string>();
            for (var node = last; node != null; node = node.Previous)
                path.Add(node.Job.Id);
            path.Reverse();
            return (fit, Outcome.Scheduled, new Schedule(finishes, path, openingMinute));
        }
    }
}
