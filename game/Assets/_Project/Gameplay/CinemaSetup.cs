using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaSetup
    {
        public sealed class Activity
        {
            public readonly string Id;
            public readonly long DurationMinutes;
            public readonly IReadOnlyList<string> Predecessors;

            public Activity(string id, long durationMinutes, params string[] predecessors)
            {
                Id = id;
                DurationMinutes = durationMinutes;
                Predecessors = predecessors;
            }
        }

        public enum Status { InvalidData, UnknownPredecessor, Cycle, Overflow, OnTime, Late }

        public sealed class Result
        {
            public readonly Status Status;
            public readonly long? ReadyMinute;
            public readonly long? SlackMinutes;

            internal Result(Status status, long? ready = null, long? slack = null)
            {
                Status = status;
                ReadyMinute = ready;
                SlackMinutes = slack;
            }
        }

        private sealed class Node
        {
            public readonly Activity Activity;
            public readonly List<Node> Successors = new List<Node>();
            public int Remaining;
            public long EarliestStart;

            public Node(Activity activity, long arrival)
            {
                Activity = activity;
                Remaining = activity.Predecessors.Count;
                EarliestStart = arrival;
            }
        }

        // Absolute simulation minutes. Only compatible cargo produces an operation result.
        public static (CargoFit.Verdict Verdict, Result Setup) Evaluate(
            CargoFit.Feature? declared, long arrivalMinute, long screeningMinute,
            IReadOnlyList<Activity> activities)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            return (verdict, Schedule(arrivalMinute, screeningMinute, activities));
        }

        private static Result Schedule(long arrival, long screening, IReadOnlyList<Activity> activities)
        {
            if (arrival < 0 || screening < 0 || activities == null || activities.Count == 0)
                return new Result(Status.InvalidData);

            var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
            var available = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var activity in activities)
            {
                if (activity == null || string.IsNullOrWhiteSpace(activity.Id) ||
                    activity.DurationMinutes <= 0 || activity.Predecessors == null ||
                    nodes.ContainsKey(activity.Id))
                    return new Result(Status.InvalidData);

                nodes.Add(activity.Id, new Node(activity, arrival));
                if (activity.Predecessors.Count == 0)
                    available.Add(activity.Id);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var activity in activities)
            {
                var node = nodes[activity.Id];
                seen.Clear();
                foreach (string id in activity.Predecessors)
                {
                    if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                        return new Result(Status.InvalidData);
                    if (!nodes.TryGetValue(id, out var predecessor))
                        return new Result(Status.UnknownPredecessor);
                    predecessor.Successors.Add(node);
                }
            }

            // Kahn's algorithm. Parallel branches meet at the latest predecessor finish.
            long ready = arrival;
            int completed = 0;
            while (available.Count > 0)
            {
                string id = available.Min;
                available.Remove(id);
                var node = nodes[id];
                if (node.Activity.DurationMinutes > long.MaxValue - node.EarliestStart)
                    return new Result(Status.Overflow);

                long finish = node.EarliestStart + node.Activity.DurationMinutes;
                ready = Math.Max(ready, finish);
                completed++;
                foreach (var next in node.Successors)
                {
                    next.EarliestStart = Math.Max(next.EarliestStart, finish);
                    if (--next.Remaining == 0)
                        available.Add(next.Activity.Id);
                }
            }

            if (completed != nodes.Count)
                return new Result(Status.Cycle);

            long slack = screening - ready;
            return new Result(slack >= 0 ? Status.OnTime : Status.Late, ready, slack);
        }
    }
}
