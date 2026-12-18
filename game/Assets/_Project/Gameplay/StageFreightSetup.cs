using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightSetup
    {
        public sealed class Stage
        {
            public readonly string Id;
            public readonly long Minutes;
            public readonly IReadOnlyList<string> Predecessors;

            public Stage(string id, long minutes, params string[] predecessors)
            {
                Id = id;
                Minutes = minutes;
                Predecessors = predecessors;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Feasible }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? LatestUnloadStart;
            public readonly long? SlackMinutes;

            internal Result(Status state, long? latest = null, long? slack = null)
            {
                State = state;
                LatestUnloadStart = latest;
                SlackMinutes = slack;
            }
        }

        private sealed class Node
        {
            public readonly List<string> Successors = new List<string>();
            public int Remaining;
            public long EarliestStart;
        }

        // Absolute simulation minutes. Completion exactly at rehearsal is allowed.
        public static Result Calculate(CargoFit.Feature? declared, long eta, long rehearsal,
            long unloadMinutes, IReadOnlyList<Stage> stages)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (eta < 0 || rehearsal < 0 || unloadMinutes < 0 || stages == null)
                return invalid;

            var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
            var ready = new SortedSet<string>(StringComparer.Ordinal);
            var definitions = new Dictionary<string, Stage>(StringComparer.Ordinal);
            foreach (var stage in stages)
            {
                if (stage == null || string.IsNullOrWhiteSpace(stage.Id) || stage.Minutes < 0 ||
                    stage.Predecessors == null || nodes.ContainsKey(stage.Id))
                    return invalid;
                nodes.Add(stage.Id, new Node { Remaining = stage.Predecessors.Count });
                definitions.Add(stage.Id, stage);
                if (stage.Predecessors.Count == 0) ready.Add(stage.Id);
            }

            foreach (var stage in stages)
            {
                foreach (var id in stage.Predecessors)
                {
                    if (string.IsNullOrWhiteSpace(id) || !nodes.TryGetValue(id, out var parent))
                        return invalid;
                    parent.Successors.Add(stage.Id);
                }
            }

            // Times relative to unloading. A join waits for the last branch to finish.
            long duration = unloadMinutes;
            int visited = 0;
            while (ready.Count > 0)
            {
                string id = ready.Min;
                ready.Remove(id);
                visited++;
                var node = nodes[id];
                long start = Math.Max(unloadMinutes, node.EarliestStart);
                long minutes = definitions[id].Minutes;
                if (minutes > long.MaxValue - start) return invalid;
                long end = start + minutes;
                duration = Math.Max(duration, end);
                foreach (var next in node.Successors)
                {
                    var child = nodes[next];
                    child.EarliestStart = Math.Max(child.EarliestStart, end);
                    if (--child.Remaining == 0) ready.Add(next);
                }
            }

            if (visited != nodes.Count) return invalid; // Cycle, including disconnected cycles.
            long latest = rehearsal - duration;
            if (latest < long.MinValue + eta) return invalid;
            long slack = latest - eta;
            // A negative theoretical deadline lies before simulation time zero.
            return new Result(slack < 0 ? Status.NoSolution : Status.Feasible,
                latest < 0 ? (long?)null : latest, slack);
        }
    }
}
