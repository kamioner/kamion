using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapKey
    {
        public readonly struct Map
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> AllowedCodes;

            public Map(string id, IReadOnlyList<string> allowedCodes)
            {
                Id = id;
                AllowedCodes = allowedCodes;
            }
        }

        public readonly struct Legend
        {
            public readonly string Id;
            public readonly string Code;

            public Legend(string id, string code)
            {
                Id = id;
                Code = code;
            }
        }

        public enum Outcome { NotRun, InvalidData, Complete, Partial }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<(string MapId, string LegendId)> Matches { get; }
            public IReadOnlyList<string> UnmatchedMapIds { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                IReadOnlyList<(string, string)> matches = null, IReadOnlyList<string> unmatched = null)
            {
                Verdict = verdict;
                Status = status;
                Matches = matches ?? Array.Empty<(string, string)>();
                UnmatchedMapIds = unmatched ?? Array.Empty<string>();
            }
        }

        public static Result Assign(CargoFit.Feature? declared, IReadOnlyList<Map> maps,
            IReadOnlyList<Legend> legends)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NotRun);
            if (maps == null || legends == null)
                return new Result(verdict, Outcome.InvalidData);

            var byCode = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var legendIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var legend in legends)
            {
                if (string.IsNullOrWhiteSpace(legend.Id) || !legendIds.Add(legend.Id) ||
                    string.IsNullOrWhiteSpace(legend.Code))
                    return new Result(verdict, Outcome.InvalidData);
                if (!byCode.TryGetValue(legend.Code, out var ids))
                    byCode.Add(legend.Code, ids = new List<string>());
                ids.Add(legend.Id);
            }

            var candidates = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var map in maps)
            {
                if (string.IsNullOrWhiteSpace(map.Id) || candidates.ContainsKey(map.Id) || map.AllowedCodes == null)
                    return new Result(verdict, Outcome.InvalidData);
                var options = new List<string>();
                var codes = new HashSet<string>(StringComparer.Ordinal);
                foreach (string code in map.AllowedCodes)
                {
                    if (string.IsNullOrWhiteSpace(code) || !codes.Add(code))
                        return new Result(verdict, Outcome.InvalidData);
                    if (byCode.TryGetValue(code, out var ids))
                        options.AddRange(ids);
                }
                options.Sort(StringComparer.Ordinal);
                candidates.Add(map.Id, options);
            }

            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var unmatched = new List<string>();
            foreach (string mapId in candidates.Keys)
                if (!Augment(mapId, candidates, owner))
                    unmatched.Add(mapId);

            var matches = new List<(string MapId, string LegendId)>();
            foreach (var pair in owner)
                matches.Add((pair.Value, pair.Key));
            matches.Sort((left, right) => string.CompareOrdinal(left.MapId, right.MapId));
            return new Result(verdict, unmatched.Count == 0 ? Outcome.Complete : Outcome.Partial,
                matches.AsReadOnly(), unmatched.AsReadOnly());
        }

        static bool Augment(string root, SortedDictionary<string, List<string>> candidates,
            Dictionary<string, string> owner)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var path = new Stack<(string MapId, int Index)>();
            path.Push((root, 0));
            while (path.Count > 0)
            {
                var (mapId, index) = path.Pop();
                var options = candidates[mapId];
                if (index == options.Count) continue;
                string legendId = options[index];
                path.Push((mapId, index + 1));
                if (!visited.Add(legendId)) continue;
                if (owner.TryGetValue(legendId, out string previous))
                {
                    path.Push((previous, 0));
                    continue;
                }

                while (path.Count > 0)
                {
                    var (current, next) = path.Pop();
                    owner[candidates[current][next - 1]] = current;
                }
                return true;
            }
            return false;
        }
    }
}
