using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardSlateRun
    {
        public readonly struct Order
        {
            public readonly string SetId;
            public readonly int Count;

            public Order(string setId, int count) => (SetId, Count) = (setId, count);
        }

        public readonly struct Slate
        {
            public readonly string Id, SetId;
            public readonly int Index;

            public Slate(string id, string setId, int index) => (Id, SetId, Index) = (id, setId, index);
        }

        public sealed class SetReport
        {
            public string SetId { get; }
            public int Expected { get; }
            public IReadOnlyList<Slate> Duplicates { get; }
            public IReadOnlyList<Slate> Foreign { get; }
            public int MissingCount { get; }
            public bool CanRelease => MissingCount == 0 && Duplicates.Count == 0 && Foreign.Count == 0;

            private readonly HashSet<int> seen = new HashSet<int>();

            // Enumerate on demand so a sparse order does not allocate Expected entries.
            public IEnumerable<int> Missing
            {
                get
                {
                    for (long i = 1; i <= Expected; i++)
                        if (!seen.Contains((int)i)) yield return (int)i;
                }
            }

            internal SetReport(Order order, List<Slate> slates)
            {
                SetId = order.SetId;
                Expected = order.Count;
                var duplicates = new List<Slate>();
                var foreign = new List<Slate>();
                int matched = 0;
                foreach (var slate in slates)
                {
                    bool first = seen.Add(slate.Index);
                    if (!first) duplicates.Add(slate);
                    if (slate.Index < 1 || slate.Index > Expected) foreign.Add(slate);
                    else if (first) matched++;
                }
                MissingCount = Expected - matched;
                Duplicates = duplicates.AsReadOnly();
                Foreign = foreign.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<SetReport> Sets { get; }
            public bool CanRelease { get; }

            internal Result(CargoFit.Verdict fit, List<SetReport> sets)
            {
                Fit = fit;
                Sets = sets.AsReadOnly();
                CanRelease = fit == CargoFit.Verdict.Compatible && sets.TrueForAll(s => s.CanRelease);
            }
        }

        // Invalid manifests throw. Valid but unfulfillable orders return diagnostics.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Order> orders,
            IReadOnlyList<Slate> slates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var reports = new List<SetReport>();
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit, reports);

            if (orders == null) throw new ArgumentNullException(nameof(orders));
            if (slates == null) throw new ArgumentNullException(nameof(slates));
            if (orders.Count == 0) throw new ArgumentException("No orders.", nameof(orders));

            var groups = new Dictionary<string, List<Slate>>(StringComparer.Ordinal);
            var sequence = new List<Order>();
            foreach (var order in orders)
            {
                if (order.Count <= 0) throw new ArgumentOutOfRangeException(nameof(orders));
                if (string.IsNullOrWhiteSpace(order.SetId) || groups.ContainsKey(order.SetId))
                    throw new ArgumentException("Missing or duplicate set ID.", nameof(orders));
                groups.Add(order.SetId, new List<Slate>());
                sequence.Add(order);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slate in slates)
            {
                if (string.IsNullOrWhiteSpace(slate.Id) || string.IsNullOrWhiteSpace(slate.SetId)
                    || !ids.Add(slate.Id))
                    throw new ArgumentException("Missing ID or duplicate slate ID.", nameof(slates));

                // Unordered sets follow ordered sets in first occurrence order.
                if (!groups.TryGetValue(slate.SetId, out var group))
                {
                    group = new List<Slate>();
                    groups.Add(slate.SetId, group);
                    sequence.Add(new Order(slate.SetId, 0));
                }
                group.Add(slate);
            }

            foreach (var order in sequence)
                reports.Add(new SetReport(order, groups[order.SetId]));
            return new Result(fit, reports);
        }
    }
}
