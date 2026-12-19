using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageRackOrder
    {
        public enum Outcome { BlockedByFit, InvalidData, Infeasible, Planned }

        public sealed class Stop
        {
            public string Id { get; }
            public IReadOnlyList<string> PalletIds { get; }

            public Stop(string id, IReadOnlyList<string> palletIds)
            {
                Id = id;
                PalletIds = palletIds;
            }
        }

        public sealed class Visit
        {
            public string StopId { get; }
            public IReadOnlyList<string> SetAsideIds { get; }
            public long ExtraMoves => 2L * SetAsideIds.Count;

            internal Visit(string stopId, List<string> setAside)
            {
                StopId = stopId;
                SetAsideIds = setAside.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Visit> Visits { get; }
            public IReadOnlyList<string> RemainingFromDoors { get; }
            public long ExtraMoves { get; }

            internal Plan(List<Visit> visits, LinkedList<string> row, long total)
            {
                Visits = visits.AsReadOnly();
                RemainingFromDoors = new List<string>(row).AsReadOnly();
                ExtraMoves = total;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Plan Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> fromDoors, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.BlockedByFit, null);
            if (fromDoors == null || stops == null)
                return (fit, Outcome.InvalidData, null);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in fromDoors)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    return (fit, Outcome.InvalidData, null);

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            var requested = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (stop == null || string.IsNullOrWhiteSpace(stop.Id) ||
                    !stopIds.Add(stop.Id) || stop.PalletIds == null)
                    return (fit, Outcome.InvalidData, null);

                requested.Clear();
                foreach (string id in stop.PalletIds)
                    if (!known.Contains(id) || !requested.Add(id))
                        return (fit, Outcome.InvalidData, null);
            }

            requested.Clear();
            var row = new LinkedList<string>(fromDoors);
            var visits = new List<Visit>();
            long total = 0;
            foreach (var stop in stops)
            {
                requested.UnionWith(stop.PalletIds);
                var setAside = new List<string>();
                var node = row.First;
                // Leaving blockers linked models putting them back in reverse removal order.
                while (requested.Count > 0)
                {
                    if (node == null)
                        return (fit, Outcome.Infeasible, null);
                    var next = node.Next;
                    if (requested.Remove(node.Value))
                        row.Remove(node);
                    else
                        setAside.Add(node.Value);
                    node = next;
                }

                var visit = new Visit(stop.Id, setAside);
                visits.Add(visit);
                // At most 2 * Int32.MaxValue moves per visit and Int32.MaxValue visits.
                total = checked(total + visit.ExtraMoves);
            }
            return (fit, Outcome.Planned, new Plan(visits, row, total));
        }
    }
}
