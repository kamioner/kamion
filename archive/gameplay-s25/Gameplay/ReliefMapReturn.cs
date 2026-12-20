using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapReturn
    {
        public enum Action { Load, Issue, Collect, Return }
        public enum Outcome { Skipped, InvalidData, IllegalMove, Complete }

        public readonly struct Move
        {
            public readonly string CaseId;
            public readonly Action Kind;
            public readonly string SchoolId;

            public Move(string caseId, Action kind, string schoolId = null)
            {
                CaseId = caseId;
                Kind = kind;
                SchoolId = schoolId;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Zero-based. A missing index means no individual move failed.
            public int? Index { get; }
            public IReadOnlyList<string> InTruck { get; }
            public IReadOnlyDictionary<string, IReadOnlyList<string>> AtSchools { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? index = null,
                IReadOnlyList<string> truck = null,
                IReadOnlyDictionary<string, IReadOnlyList<string>> schools = null)
            {
                Fit = fit;
                Status = status;
                Index = index;
                InTruck = truck ?? Array.Empty<string>();
                AtSchools = schools ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<string> caseIds,
            IReadOnlyList<string> schoolIds, IReadOnlyList<Move> moves)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);
            if (caseIds == null || schoolIds == null || moves == null)
                return new Result(fit, Outcome.InvalidData);

            // Null denotes the base, empty denotes the truck. Neither is a valid school ID.
            const string truck = "";
            var locations = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in caseIds)
            {
                if (!ValidId(id) || locations.ContainsKey(id))
                    return new Result(fit, Outcome.InvalidData);
                locations.Add(id, null);
            }

            var schools = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in schoolIds)
                if (!ValidId(id) || !schools.Add(id))
                    return new Result(fit, Outcome.InvalidData);

            for (int i = 0; i < moves.Count; i++)
            {
                Move move = moves[i];
                if (move.CaseId == null || !locations.TryGetValue(move.CaseId, out string current))
                    return new Result(fit, Outcome.InvalidData, i);

                string from, to;
                switch (move.Kind)
                {
                    case Action.Load: from = null; to = truck; break;
                    case Action.Issue: from = truck; to = move.SchoolId; break;
                    case Action.Collect: from = move.SchoolId; to = truck; break;
                    case Action.Return: from = truck; to = null; break;
                    default: return new Result(fit, Outcome.InvalidData, i);
                }

                bool needsSchool = move.Kind == Action.Issue || move.Kind == Action.Collect;
                if (needsSchool ? !schools.Contains(move.SchoolId) : move.SchoolId != null)
                    return new Result(fit, Outcome.InvalidData, i);
                if (current != from)
                    return new Result(fit, Outcome.IllegalMove, i);
                locations[move.CaseId] = to;
            }

            var aboard = new List<string>();
            var groups = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var pair in locations)
            {
                if (pair.Value == null) continue;
                if (pair.Value == truck)
                {
                    aboard.Add(pair.Key);
                    continue;
                }
                if (!groups.TryGetValue(pair.Value, out var group))
                    groups.Add(pair.Value, group = new List<string>());
                group.Add(pair.Key);
            }

            var outside = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (var group in groups)
                outside.Add(group.Key, group.Value.AsReadOnly());
            return new Result(fit, Outcome.Complete, truck: aboard.AsReadOnly(), schools: outside);
        }
    }
}
