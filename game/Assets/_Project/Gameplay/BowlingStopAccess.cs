using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingStopAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StopId;

            public Pallet(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public enum Outcome { InvalidData, Clear, Blocked }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome? Status;
            public readonly string StopId;
            public readonly string ObstacleId;

            internal Result(CargoFit.Verdict fit, Outcome? status = null,
                string stopId = null, string obstacleId = null)
            {
                Fit = fit;
                Status = status;
                StopId = stopId;
                ObstacleId = obstacleId;
            }
        }

        /// <summary>Stops are unique and ordered. Each stack starts at the top.
        /// Empty stacks and stops without deliveries require no action.</summary>
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<IReadOnlyList<Pallet>> stacks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (stops == null || stops.Count == 0 || stacks == null || stacks.Count == 0)
                return invalid;

            // One stack index per pallet due, including repeated deliveries to the same stop.
            var due = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop) || due.ContainsKey(stop)) return invalid;
                due.Add(stop, new List<int>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i] == null) return invalid;
                foreach (var pallet in stacks[i])
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        pallet.StopId == null || !due.TryGetValue(pallet.StopId, out var deliveries))
                        return invalid;
                    deliveries.Add(i);
                }
            }

            var top = new int[stacks.Count];
            foreach (string stop in stops)
            {
                string obstacle = null;
                foreach (int i in due[stop])
                {
                    // Each visit consumes at most one pallet, so top stays within stack size.
                    var pallet = stacks[i][top[i]];
                    if (pallet.StopId == stop) top[i]++;
                    else if (obstacle == null || string.CompareOrdinal(pallet.Id, obstacle) < 0)
                        obstacle = pallet.Id;
                }
                if (obstacle != null) return new Result(fit, Outcome.Blocked, stop, obstacle);
            }
            return new Result(fit, Outcome.Clear);
        }
    }
}
