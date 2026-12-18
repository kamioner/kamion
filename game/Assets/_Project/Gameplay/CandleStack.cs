using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleStack
    {
        public sealed class Issue
        {
            public string PalletId { get; }
            public IReadOnlyList<string> Blockers { get; }

            internal Issue(string id, List<string> blockers)
            {
                PalletId = id;
                Blockers = blockers.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Issue> Issues { get; }
            public int Peak { get; }
            public Issue FirstOverCapacity { get; }
            public bool Fits => FirstOverCapacity == null;

            internal Plan(List<Issue> issues, int peak, Issue firstOverCapacity)
            {
                Issues = issues.AsReadOnly();
                Peak = peak;
                FirstOverCapacity = firstOverCapacity;
            }
        }

        // A partial order is legal. Invalid course data throws ArgumentException.
        // Only a compatible vehicle gets a plan, including when the buffer is too small.
        public static (CargoFit.Verdict Status, Plan Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> fromDoors,
            IReadOnlyList<string> order, int capacity)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (fromDoors == null) throw new ArgumentNullException(nameof(fromDoors));
            if (order == null) throw new ArgumentNullException(nameof(order));
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));

            var row = new LinkedList<string>();
            var positions = new Dictionary<string, LinkedListNode<string>>(StringComparer.Ordinal);
            foreach (string id in fromDoors)
            {
                if (string.IsNullOrWhiteSpace(id) || positions.ContainsKey(id))
                    throw new ArgumentException("Expected unique, nonblank pallet IDs.", nameof(fromDoors));
                positions.Add(id, row.AddLast(id));
            }

            var requested = new List<LinkedListNode<string>>();
            foreach (string id in order)
            {
                if (string.IsNullOrWhiteSpace(id) || !positions.TryGetValue(id, out var target))
                    throw new ArgumentException("Blank, unknown or repeated pallet ID.", nameof(order));
                positions.Remove(id);
                requested.Add(target);
            }

            var issues = new List<Issue>();
            int peak = 0;
            Issue first = null;
            foreach (var target in requested)
            {
                // Restoring the prefix in order is equivalent to removing only the target.
                var blockers = new List<string>();
                for (var node = row.First; node != target; node = node.Next)
                    blockers.Add(node.Value);
                row.Remove(target);

                var issue = new Issue(target.Value, blockers);
                issues.Add(issue);
                peak = Math.Max(peak, blockers.Count);
                if (first == null && blockers.Count > capacity)
                    first = issue;
            }
            return (fit.Status, new Plan(issues, peak, first));
        }
    }
}
