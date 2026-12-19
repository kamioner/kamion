using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingLaneRelease
    {
        public readonly struct Lane
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> RequiredModules;
            public readonly long AssemblyMinutes;

            public Lane(string id, IReadOnlyList<string> requiredModules, long assemblyMinutes)
            {
                Id = id;
                RequiredModules = requiredModules;
                AssemblyMinutes = assemblyMinutes;
            }
        }

        public readonly struct Delivery
        {
            public readonly string ModuleId;
            public readonly long Minute;

            public Delivery(string moduleId, long minute)
            {
                ModuleId = moduleId;
                Minute = minute;
            }
        }

        // A null minute means at least one required module never arrived.
        public readonly struct Release
        {
            public readonly string LaneId;
            public readonly long? ReadyMinute;

            internal Release(string laneId, long? readyMinute)
            {
                LaneId = laneId;
                ReadyMinute = readyMinute;
            }
        }

        // Deliveries are events. Repeated arrivals do not delay assembly.
        public static (CargoFit.Verdict Status, IReadOnlyList<Release> Releases) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Lane> lanes, IReadOnlyList<Delivery> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            if (deliveries == null) throw new ArgumentNullException(nameof(deliveries));

            var arrivals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var delivery in deliveries)
            {
                if (string.IsNullOrWhiteSpace(delivery.ModuleId) || delivery.Minute < 0)
                    throw new ArgumentException("Invalid module ID or delivery minute.", nameof(deliveries));
                if (!arrivals.TryGetValue(delivery.ModuleId, out long first) || delivery.Minute < first)
                    arrivals[delivery.ModuleId] = delivery.Minute;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Release>(lanes.Count);
            foreach (var lane in lanes)
            {
                if (string.IsNullOrWhiteSpace(lane.Id) || !ids.Add(lane.Id))
                    throw new ArgumentException("Missing or duplicate lane ID.", nameof(lanes));
                if (lane.AssemblyMinutes < 0 || lane.RequiredModules == null || lane.RequiredModules.Count == 0)
                    throw new ArgumentException("Invalid assembly duration or empty requirements.", nameof(lanes));

                var required = new HashSet<string>(StringComparer.Ordinal);
                long? start = 0;
                foreach (string module in lane.RequiredModules)
                {
                    if (string.IsNullOrWhiteSpace(module) || !required.Add(module))
                        throw new ArgumentException("Missing or duplicate requirement ID.", nameof(lanes));
                    if (!arrivals.TryGetValue(module, out long minute))
                        start = null;
                    else if (start.HasValue)
                        start = Math.Max(start.Value, minute);
                }
                results.Add(new Release(lane.Id, checked(start + lane.AssemblyMinutes)));
            }

            results.Sort((a, b) =>
            {
                if (a.ReadyMinute.HasValue != b.ReadyMinute.HasValue)
                    return a.ReadyMinute.HasValue ? -1 : 1;
                int time = Nullable.Compare(a.ReadyMinute, b.ReadyMinute);
                return time != 0 ? time : string.CompareOrdinal(a.LaneId, b.LaneId);
            });
            return (fit.Status, results.AsReadOnly());
        }
    }
}
