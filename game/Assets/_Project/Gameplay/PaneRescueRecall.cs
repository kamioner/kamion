using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueRecall
    {
        public readonly struct Pane
        {
            public readonly string Id;
            public readonly string BatchId;

            public Pane(string id, string batchId)
            {
                Id = id;
                BatchId = batchId;
            }
        }

        // A mount replaces any previous address. Only Detach clears it.
        public readonly struct Change
        {
            public readonly string PaneId;
            public readonly string AddressId;
            internal readonly bool Detached;

            private Change(string paneId, string addressId, bool detached)
            {
                PaneId = paneId;
                AddressId = addressId;
                Detached = detached;
            }

            public static Change Mount(string paneId, string addressId) =>
                new Change(paneId, addressId, false);

            public static Change Detach(string paneId) => new Change(paneId, null, true);
        }

        public sealed class Visit
        {
            public string AddressId { get; }
            public IReadOnlyList<string> PaneIds { get; }

            internal Visit(string addressId, List<string> ids)
            {
                AddressId = addressId;
                PaneIds = ids.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Visit> Visits { get; }
            public IReadOnlyList<string> DetachedIds { get; }

            internal Plan(List<Visit> visits, List<string> detached)
            {
                Visits = visits.AsReadOnly();
                DetachedIds = detached.AsReadOnly();
            }
        }

        // Invalid records throw after the cargo gate. Compatible + null means no
        // matching panes. A matching pane without a mount is tracked as detached.
        public static (CargoFit.Verdict Status, Plan Result) Build(
            CargoFit.Feature? declared, string batchId,
            IReadOnlyList<Pane> panes, IReadOnlyList<Change> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            RequireId(batchId, nameof(batchId));
            if (panes == null) throw new ArgumentNullException(nameof(panes));
            if (history == null) throw new ArgumentNullException(nameof(history));

            var locations = new Dictionary<string, string>(StringComparer.Ordinal);
            var affected = new List<string>();
            foreach (var pane in panes)
            {
                RequireId(pane.Id, nameof(panes));
                RequireId(pane.BatchId, nameof(panes));
                if (!locations.TryAdd(pane.Id, null))
                    throw new ArgumentException("Duplicate pane ID.", nameof(panes));
                if (pane.BatchId == batchId) affected.Add(pane.Id);
            }

            foreach (var change in history)
            {
                RequireId(change.PaneId, nameof(history));
                if (!locations.ContainsKey(change.PaneId))
                    throw new ArgumentException("Undefined pane ID.", nameof(history));
                if (!change.Detached) RequireId(change.AddressId, nameof(history));
                locations[change.PaneId] = change.AddressId;
            }

            if (affected.Count == 0) return (fit.Status, null);
            affected.Sort(StringComparer.Ordinal);
            var groups = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var detached = new List<string>();
            foreach (string id in affected)
            {
                string address = locations[id];
                if (address == null)
                {
                    detached.Add(id);
                    continue;
                }

                if (!groups.TryGetValue(address, out var ids))
                    groups.Add(address, ids = new List<string>());
                ids.Add(id);
            }

            var visits = new List<Visit>();
            foreach (var group in groups) visits.Add(new Visit(group.Key, group.Value));
            return (fit.Status, new Plan(visits, detached));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty ID without outer whitespace.", parameter);
        }
    }
}
