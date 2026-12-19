using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetRecall
    {
        public enum ActionKind { Load, Issue, Return }
        public enum Outcome { InvalidData, Infeasible, Success }

        public readonly struct Movement
        {
            public readonly long Minute;
            public readonly ActionKind Kind;
            public readonly string CrateId;
            public readonly string TeamId;

            public Movement(long minute, ActionKind kind, string crateId, string teamId = null)
            {
                Minute = minute;
                Kind = kind;
                CrateId = crateId;
                TeamId = teamId;
            }
        }

        public sealed class Snapshot
        {
            public IReadOnlyList<string> InTruck { get; }
            public IReadOnlyList<(string CrateId, string TeamId)> ToCollect { get; }

            internal Snapshot(SortedDictionary<string, string> holders)
            {
                var truck = new List<string>();
                var collect = new List<(string, string)>();
                foreach (var entry in holders)
                {
                    if (entry.Value == null) truck.Add(entry.Key);
                    else collect.Add((entry.Key, entry.Value));
                }
                InTruck = truck.AsReadOnly();
                ToCollect = collect.AsReadOnly();
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Trim() == id;

        // Load defines a crate once. A null holder means it is in the truck.
        // Validate the entire log, replay only through the cancellation minute (inclusive).
        public static (CargoFit.Verdict Fit, Outcome? Status, Snapshot Result) Evaluate(
            CargoFit.Feature? declared, long cancellationMinute, IReadOnlyList<Movement> log)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (cancellationMinute < 0 || log == null) return (fit, Outcome.InvalidData, null);

            var definitions = new HashSet<string>(StringComparer.Ordinal);
            var holders = new SortedDictionary<string, string>(StringComparer.Ordinal);
            long previous = 0;
            bool feasible = true;
            foreach (var move in log)
            {
                if (move.Minute < previous || !ValidId(move.CrateId))
                    return (fit, Outcome.InvalidData, null);
                previous = move.Minute;

                switch (move.Kind)
                {
                    case ActionKind.Load:
                        if (move.TeamId != null || !definitions.Add(move.CrateId))
                            return (fit, Outcome.InvalidData, null);
                        if (move.Minute <= cancellationMinute) holders.Add(move.CrateId, null);
                        break;
                    case ActionKind.Issue:
                    case ActionKind.Return:
                        if (!ValidId(move.TeamId)) return (fit, Outcome.InvalidData, null);
                        if (move.Minute > cancellationMinute || !feasible) break;
                        bool issue = move.Kind == ActionKind.Issue;
                        if (!holders.TryGetValue(move.CrateId, out var holder) ||
                            holder != (issue ? null : move.TeamId))
                            feasible = false;
                        else
                            holders[move.CrateId] = issue ? move.TeamId : null;
                        break;
                    default:
                        return (fit, Outcome.InvalidData, null);
                }
            }
            if (!feasible) return (fit, Outcome.Infeasible, null);
            return (fit, Outcome.Success, new Snapshot(holders));
        }
    }
}
