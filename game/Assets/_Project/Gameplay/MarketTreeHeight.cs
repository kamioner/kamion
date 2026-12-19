using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MarketTreeHeight
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Fulfilled }

        public readonly struct Stall
        {
            public readonly string Id;
            public readonly int MinMm, MaxMm, Demand;

            public Stall(string id, int minMm, int maxMm, int demand)
            {
                Id = id;
                MinMm = minMm;
                MaxMm = maxMm;
                Demand = demand;
            }
        }

        public readonly struct Tree
        {
            public readonly string Id, StallId;
            public readonly int HeightMm;
            public readonly bool Damaged;

            public Tree(string id, string stallId, int heightMm, bool damaged = false)
            {
                Id = id;
                StallId = stallId;
                HeightMm = heightMm;
                Damaged = damaged;
            }
        }

        public sealed class Allocation
        {
            public string StallId { get; }
            public IReadOnlyList<string> Selected { get; }
            public IReadOnlyList<string> OutsideRange { get; }
            public int Shortfall { get; }

            internal Allocation(Stall stall, List<Tree> trees)
            {
                StallId = stall.Id;
                var selected = new List<string>();
                var outside = new List<string>();
                trees.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                foreach (var tree in trees)
                {
                    if (tree.HeightMm < stall.MinMm || tree.HeightMm > stall.MaxMm)
                        outside.Add(tree.Id);
                    else if (!tree.Damaged && selected.Count < stall.Demand)
                        selected.Add(tree.Id);
                }

                Selected = selected.AsReadOnly();
                OutsideRange = outside.AsReadOnly();
                // Liczba wybranych nigdy nie przekracza popytu. Nie sumujemy popytu stoisk.
                Shortfall = stall.Demand - selected.Count;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Allocation> Allocations)
            Evaluate(CargoFit.Feature? declared, IReadOnlyList<Stall> stalls, IReadOnlyList<Tree> trees)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (stalls == null || stalls.Count == 0 || trees == null)
                return (fit, Outcome.InvalidData, null);

            var groups = new SortedDictionary<string, (Stall Stall, List<Tree> Trees)>(StringComparer.Ordinal);
            foreach (var stall in stalls)
            {
                if (string.IsNullOrWhiteSpace(stall.Id) || groups.ContainsKey(stall.Id) ||
                    stall.MinMm <= 0 || stall.MaxMm < stall.MinMm || stall.Demand < 0)
                    return (fit, Outcome.InvalidData, null);

                groups.Add(stall.Id, (stall, new List<Tree>()));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tree in trees)
            {
                if (string.IsNullOrWhiteSpace(tree.Id) || !ids.Add(tree.Id) || tree.HeightMm <= 0 ||
                    string.IsNullOrWhiteSpace(tree.StallId) || !groups.TryGetValue(tree.StallId, out var group))
                    return (fit, Outcome.InvalidData, null);

                group.Trees.Add(tree);
            }

            var allocations = new List<Allocation>();
            var status = Outcome.Fulfilled;
            foreach (var group in groups.Values)
            {
                var allocation = new Allocation(group.Stall, group.Trees);
                if (allocation.Shortfall > 0) status = Outcome.Infeasible;
                allocations.Add(allocation);
            }
            return (fit, status, allocations.AsReadOnly());
        }
    }
}
