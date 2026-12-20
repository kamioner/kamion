using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaHeatDrop
    {
        public enum Outcome { Blocked, InvalidData, OnTime, Late }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long TravelMinutes, UnloadMinutes;

            public Stop(string id, long travelMinutes, long unloadMinutes)
            {
                Id = id;
                TravelMinutes = travelMinutes;
                UnloadMinutes = unloadMinutes;
            }
        }

        public readonly struct Package
        {
            public readonly string Id, StopId;
            public readonly long HeatStartMinute, AssemblyMinutes;

            public Package(string id, string stopId, long heatStartMinute, long assemblyMinutes)
            {
                Id = id;
                StopId = stopId;
                HeatStartMinute = heatStartMinute;
                AssemblyMinutes = assemblyMinutes;
            }
        }

        public readonly struct Delivery
        {
            public readonly string PackageId, StopId;
            public readonly long UnloadEndMinute, DeadlineMinute, SlackMinutes;

            internal Delivery(Package package, long end)
            {
                PackageId = package.Id;
                StopId = package.StopId;
                UnloadEndMinute = end;
                DeadlineMinute = checked(package.HeatStartMinute - package.AssemblyMinutes);
                SlackMinutes = checked(DeadlineMinute - end);
            }
        }

        // Stops define event order. Packages share the end of their stop's unload.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Delivery> Deliveries,
            Delivery? FirstLate) Evaluate(CargoFit.Feature? declared, long departureMinute,
            IReadOnlyList<Stop> stops, IReadOnlyList<Package> packages)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null, null);

            if (departureMinute < 0 || stops == null || stops.Count == 0 ||
                packages == null || packages.Count == 0)
                return (fit, Outcome.InvalidData, null, null);

            var groups = new Dictionary<string, List<Package>>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.TravelMinutes < 0 ||
                    stop.UnloadMinutes < 0 || groups.ContainsKey(stop.Id))
                    return (fit, Outcome.InvalidData, null, null);
                groups.Add(stop.Id, new List<Package>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var package in packages)
            {
                if (string.IsNullOrWhiteSpace(package.Id) || !ids.Add(package.Id) ||
                    package.HeatStartMinute < 0 || package.AssemblyMinutes < 0 ||
                    package.StopId == null || !groups.TryGetValue(package.StopId, out var group))
                    return (fit, Outcome.InvalidData, null, null);
                group.Add(package);
            }

            var deliveries = new List<Delivery>(packages.Count);
            Delivery? firstLate = null;
            long end = departureMinute;
            try
            {
                foreach (var stop in stops)
                {
                    end = checked(end + stop.TravelMinutes + stop.UnloadMinutes);
                    var group = groups[stop.Id];
                    group.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                    foreach (var package in group)
                    {
                        var delivery = new Delivery(package, end);
                        deliveries.Add(delivery);
                        if (!firstLate.HasValue && delivery.SlackMinutes < 0)
                            firstLate = delivery;
                    }
                }
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null, null);
            }

            return (fit, firstLate.HasValue ? Outcome.Late : Outcome.OnTime,
                deliveries.AsReadOnly(), firstLate);
        }
    }
}
