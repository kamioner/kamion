using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BirdingScopeMatch
    {
        public readonly struct Point
        {
            public readonly string Id, Prism;
            public readonly int MinMm, MaxMm, Demand;

            public Point(string id, string prism, int minMm, int maxMm, int demand)
            {
                Id = id;
                Prism = prism;
                MinMm = minMm;
                MaxMm = maxMm;
                Demand = demand;
            }
        }

        public readonly struct Scope
        {
            public readonly string Id, Prism;
            public readonly int DiameterMm;
            public readonly bool Damaged;

            public Scope(string id, string prism, int diameterMm, bool damaged = false)
            {
                Id = id;
                Prism = prism;
                DiameterMm = diameterMm;
                Damaged = damaged;
            }
        }

        public enum Status { Blocked, InvalidData, Infeasible, Covered }

        public sealed class Allocation
        {
            public string PointId { get; }
            public IReadOnlyList<string> Assigned { get; }
            private readonly int demand;
            public int Missing => demand - Assigned.Count;
            public IReadOnlyList<string> Damaged { get; }
            public IReadOnlyList<string> WrongPrism { get; }
            public IReadOnlyList<string> OutsideRange { get; }

            internal Allocation(Point point, List<string> assigned, List<string> damaged,
                List<string> wrongPrism, List<string> outsideRange)
            {
                PointId = point.Id;
                Assigned = assigned.AsReadOnly();
                demand = point.Demand;
                Damaged = damaged.AsReadOnly();
                WrongPrism = wrongPrism.AsReadOnly();
                OutsideRange = outsideRange.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Allocation> Result) Match(
            CargoFit.Feature? declared, IReadOnlyList<Point> points, IReadOnlyList<Scope> scopes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Status.Blocked, null);
            if (points == null || scopes == null || points.Count == 0)
                return (fit, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var point in points)
                if (!Valid(point.Id) || !ids.Add(point.Id) || !Valid(point.Prism) ||
                    point.MinMm <= 0 || point.MaxMm < point.MinMm || point.Demand < 0)
                    return (fit, Status.InvalidData, null);
            ids.Clear();
            foreach (var scope in scopes)
                if (!Valid(scope.Id) || !ids.Add(scope.Id) || !Valid(scope.Prism) || scope.DiameterMm <= 0)
                    return (fit, Status.InvalidData, null);

            var ordered = points.OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
            var stock = scopes.OrderBy(s => s.Id, StringComparer.Ordinal).ToArray();
            var candidates = new List<string>[ordered.Length];
            var assigned = new List<string>[ordered.Length];
            var rows = new List<Allocation>();
            var owner = new Dictionary<string, int>(StringComparer.Ordinal);
            var state = Status.Covered;
            for (int i = 0; i < ordered.Length; i++)
            {
                var point = ordered[i];
                candidates[i] = new List<string>();
                assigned[i] = new List<string>();
                var damaged = new List<string>();
                var wrong = new List<string>();
                var outside = new List<string>();
                foreach (var scope in stock)
                {
                    if (scope.Damaged) damaged.Add(scope.Id);
                    else if (scope.Prism != point.Prism) wrong.Add(scope.Id);
                    else if (scope.DiameterMm < point.MinMm || scope.DiameterMm > point.MaxMm)
                        outside.Add(scope.Id);
                    else candidates[i].Add(scope.Id);
                }

                // Each success consumes one free scope. Never expand demand into individual slots.
                for (int n = 0; n < point.Demand; n++)
                    if (!TryAssign(i, candidates, owner))
                    {
                        state = Status.Infeasible;
                        break;
                    }

                rows.Add(new Allocation(point, assigned[i], damaged, wrong, outside));
            }

            foreach (var scope in stock)
                if (owner.TryGetValue(scope.Id, out int index)) assigned[index].Add(scope.Id);
            return (fit, state, rows.AsReadOnly());
        }

        private static bool Valid(string value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();

        // Find an alternating path to a free scope without recursive calls.
        private static bool TryAssign(int start, List<string>[] candidates, Dictionary<string, int> owner)
        {
            var queue = new Queue<int>();
            var previous = new Dictionary<int, (int Point, string Scope)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int point = queue.Dequeue();
                foreach (string id in candidates[point])
                {
                    if (owner.TryGetValue(id, out int next))
                    {
                        if (next != start && !previous.ContainsKey(next))
                        {
                            previous.Add(next, (point, id));
                            queue.Enqueue(next);
                        }
                        continue;
                    }

                    owner[id] = point;
                    while (point != start)
                    {
                        var step = previous[point];
                        owner[step.Scope] = step.Point;
                        point = step.Point;
                    }
                    return true;
                }
            }
            return false;
        }
    }
}

