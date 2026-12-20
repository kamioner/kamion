using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerMaps
    {
        public enum Outcome { InvalidData, Fulfilled, Shortage }

        public readonly struct Issue
        {
            public readonly string GroupId;
            public readonly int Packs;
            public readonly int MissingMaps;

            internal Issue(string groupId, int packs, int missingMaps)
            {
                GroupId = groupId;
                Packs = packs;
                MissingMaps = missingMaps;
            }
        }

        // One stock definition per (version, category). Simultaneous starts use ordinal group IDs.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Issue> Issues) Allocate(
            CargoFit.Feature? declared, int mapsPerPack,
            IReadOnlyList<(string Version, string Category, int Packs)> stock,
            IReadOnlyList<(string Id, long StartMinute, string Version, string Category, int Runners)> groups)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (mapsPerPack <= 0 || stock == null || groups == null || groups.Count == 0)
                return (fit, Outcome.InvalidData, null);

            var remaining = new Dictionary<(string, string), int>();
            foreach (var item in stock)
            {
                if (!ValidId(item.Version) || !ValidId(item.Category) || item.Packs < 0 ||
                    !remaining.TryAdd((item.Version, item.Category), item.Packs))
                    return (fit, Outcome.InvalidData, null);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[groups.Count];
            for (int i = 0; i < order.Length; i++)
            {
                var group = groups[i];
                if (!ValidId(group.Id) || !ids.Add(group.Id) || !ValidId(group.Version) ||
                    !ValidId(group.Category) || group.StartMinute < 0 || group.Runners <= 0)
                    return (fit, Outcome.InvalidData, null);
                order[i] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                int time = groups[a].StartMinute.CompareTo(groups[b].StartMinute);
                return time != 0 ? time : string.CompareOrdinal(groups[a].Id, groups[b].Id);
            });

            var issues = new Issue[order.Length];
            var status = Outcome.Fulfilled;
            for (int i = 0; i < order.Length; i++)
            {
                var group = groups[order[i]];
                var key = (group.Version, group.Category);
                remaining.TryGetValue(key, out int available);
                int needed = 1 + (group.Runners - 1) / mapsPerPack;
                int issued = Math.Min(needed, available);
                remaining[key] = available - issued;
                // Only multiply for a partial issue, where the product is below Runners.
                int missing = issued == needed ? 0 : group.Runners - issued * mapsPerPack;
                issues[i] = new Issue(group.Id, issued, missing);
                if (missing > 0) status = Outcome.Shortage;
            }
            return (fit, status, issues);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
