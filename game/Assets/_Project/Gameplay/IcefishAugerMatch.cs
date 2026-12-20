using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishAugerMatch
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Covered }

        public sealed class Station
        {
            public string Id, BladeType;
            public int MinMm, MaxMm, Demand;
        }

        public sealed class Auger
        {
            public string Id, BladeType;
            public int DiameterMm;
            public bool Damaged;
        }

        public sealed class Allocation
        {
            public string StationId { get; internal set; }
            public int Shortage { get; internal set; }
            public readonly List<string> Assigned = new List<string>();
            public readonly List<string> Damaged = new List<string>();
            public readonly List<string> WrongType = new List<string>();
            public readonly List<string> OutOfRange = new List<string>();
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, IReadOnlyList<Allocation> Rows)
            Match(CargoFit.Feature? declared, IReadOnlyList<Station> stations, IReadOnlyList<Auger> augers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);
            if (stations == null || stations.Count == 0 || augers == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in stations)
                if (s == null || !Valid(s.Id) || !ids.Add(s.Id) || !Valid(s.BladeType) ||
                    s.MinMm <= 0 || s.MaxMm < s.MinMm || s.Demand <= 0)
                    return (verdict, Outcome.InvalidData, null);
            ids.Clear();
            foreach (var a in augers)
                if (a == null || !Valid(a.Id) || !ids.Add(a.Id) || !Valid(a.BladeType) ||
                    a.DiameterMm <= 0)
                    return (verdict, Outcome.InvalidData, null);

            var sites = new List<Station>(stations);
            var stock = new List<Auger>(augers);
            sites.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            stock.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            var rows = new Allocation[sites.Count];
            var eligible = new List<int>[sites.Count];
            var owner = new int?[stock.Count];
            var status = Outcome.Covered;
            for (int i = 0; i < sites.Count; i++)
            {
                var s = sites[i];
                var row = new Allocation { StationId = s.Id, Shortage = s.Demand };
                rows[i] = row;
                eligible[i] = new List<int>();
                for (int j = 0; j < stock.Count; j++)
                {
                    var a = stock[j];
                    if (a.Damaged) row.Damaged.Add(a.Id);
                    else if (a.BladeType != s.BladeType) row.WrongType.Add(a.Id);
                    else if (a.DiameterMm < s.MinMm || a.DiameterMm > s.MaxMm)
                        row.OutOfRange.Add(a.Id);
                    else eligible[i].Add(j);
                }

                // Never sum demands or allocate a slot per requested unit.
                while (row.Shortage > 0 && Assign(i, eligible, owner))
                    row.Shortage--;
                if (row.Shortage > 0) status = Outcome.Infeasible;
            }
            for (int j = 0; j < stock.Count; j++)
                if (owner[j].HasValue) rows[owner[j].Value].Assigned.Add(stock[j].Id);
            return (verdict, status, rows);
        }

        private static bool Valid(string value) =>
            !string.IsNullOrWhiteSpace(value) && value == value.Trim();

        // Find an augmenting path. Reassign only after reaching a free auger,
        // preserving the number already supplied to every earlier station.
        private static bool Assign(int start, List<int>[] eligible, int?[] owner)
        {
            var queue = new Queue<int>();
            var via = new Dictionary<int, (int Station, int Auger)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int site = queue.Dequeue();
                foreach (int tool in eligible[site])
                {
                    if (owner[tool].HasValue)
                    {
                        int next = owner[tool].Value;
                        if (next == start || via.ContainsKey(next)) continue;
                        via.Add(next, (site, tool));
                        queue.Enqueue(next);
                        continue;
                    }

                    owner[tool] = site;
                    while (site != start)
                    {
                        var step = via[site];
                        owner[step.Auger] = step.Station;
                        site = step.Station;
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
