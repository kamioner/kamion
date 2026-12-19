using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveRackOrder
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string StopId;

            public Crate(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Rack
        {
            public readonly string Id;
            public readonly IReadOnlyList<Crate> BottomToTop;

            public Rack(string id, IReadOnlyList<Crate> bottomToTop)
            {
                Id = id;
                BottomToTop = bottomToTop;
            }
        }

        public enum Outcome { InvalidData, Accessible, Blocked }

        // A missing outcome means CargoFit prevented the check.
        public static (CargoFit.Verdict Fit, Outcome? Result, string StopId, string RackId, string BlockingCrateId)
            Check(CargoFit.Feature? declared, IReadOnlyList<string> stops, IReadOnlyList<Rack> racks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null, null, null);

            var invalid = (fit, (Outcome?)Outcome.InvalidData, (string)null, (string)null, (string)null);
            if (stops == null || stops.Count <= 0 || racks == null || racks.Count <= 0)
                return invalid;

            var order = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                string id = stops[i];
                if (!ValidId(id) || !order.TryAdd(id, i))
                    return invalid;
            }

            var rackIds = new HashSet<string>(StringComparer.Ordinal);
            var crateIds = new HashSet<string>(StringComparer.Ordinal);
            int first = stops.Count;
            string rackId = null;
            string blocker = null;
            foreach (var rack in racks)
            {
                var crates = rack.BottomToTop;
                if (!ValidId(rack.Id) || !rackIds.Add(rack.Id) || crates == null || crates.Count < 0)
                    return invalid;

                int latest = -1;
                int earliestBlocked = stops.Count;
                for (int i = crates.Count - 1; i >= 0; i--)
                {
                    var crate = crates[i];
                    if (!ValidId(crate.Id) || !crateIds.Add(crate.Id) ||
                        !ValidId(crate.StopId) || !order.TryGetValue(crate.StopId, out int stop))
                        return invalid;

                    if (stop < latest)
                        earliestBlocked = Math.Min(earliestBlocked, stop);
                    latest = Math.Max(latest, stop);
                }

                if (earliestBlocked == stops.Count || earliestBlocked > first ||
                    (earliestBlocked == first && string.CompareOrdinal(rack.Id, rackId) >= 0))
                    continue;

                // Skip everything unloadable through this stop. The first later
                // crate from the top is the physical obstacle, regardless of its rank.
                first = earliestBlocked;
                rackId = rack.Id;
                for (int i = crates.Count - 1; i >= 0; i--)
                {
                    if (order[crates[i].StopId] > first)
                    {
                        blocker = crates[i].Id;
                        break;
                    }
                }
            }

            if (crateIds.Count == 0)
                return invalid;
            if (blocker == null)
                return (fit, Outcome.Accessible, null, null, null);
            return (fit, Outcome.Blocked, stops[first], rackId, blocker);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
