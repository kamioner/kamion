using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupForklift
    {
        public enum Status { Unknown, Incompatible, Invalid, Overflow, Ready }

        public readonly struct Line
        {
            public readonly string ZoneId;
            public readonly long? Pallets;
            public readonly long? MinutesPerTrip;

            public Line(string zoneId, long? pallets, long? minutesPerTrip)
            {
                ZoneId = zoneId;
                Pallets = pallets;
                MinutesPerTrip = minutesPerTrip;
            }
        }

        public readonly struct Zone
        {
            public readonly string Id;
            public readonly long Pallets, Trips, Minutes;

            internal Zone(string id, long pallets, long trips, long minutes)
            {
                Id = id;
                Pallets = pallets;
                Trips = trips;
                Minutes = minutes;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Zone> Zones { get; }
            public long? Trips { get; }
            public long? Minutes { get; }

            internal Result(Status state)
            {
                State = state;
                Zones = Array.Empty<Zone>();
            }

            internal Result(List<Zone> zones, long trips, long minutes)
            {
                State = Status.Ready;
                Zones = zones.AsReadOnly();
                Trips = trips;
                Minutes = minutes;
            }
        }

        // One forklift serves zones sequentially. Minutes are elapsed simulation time.
        public static Result Plan(CargoFit.Feature? declared, long? capacity, IReadOnlyList<Line> lines)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);
            if (capacity <= 0) return new Result(Status.Invalid);
            if (!capacity.HasValue || lines == null) return new Result(Status.Unknown);

            var groups = new SortedDictionary<string, (long Pallets, long Rate)>(StringComparer.Ordinal);
            try
            {
                checked
                {
                    foreach (var line in lines)
                    {
                        if (line.ZoneId == null || !line.Pallets.HasValue || !line.MinutesPerTrip.HasValue)
                            return new Result(Status.Unknown);
                        if (string.IsNullOrWhiteSpace(line.ZoneId) || line.Pallets < 0 || line.MinutesPerTrip < 0)
                            return new Result(Status.Invalid);

                        long rate = line.MinutesPerTrip.Value;
                        if (groups.TryGetValue(line.ZoneId, out var group) && group.Rate != rate)
                            return new Result(Status.Invalid);
                        groups[line.ZoneId] = (group.Pallets + line.Pallets.Value, rate);
                    }

                    var zones = new List<Zone>(groups.Count);
                    long totalTrips = 0, totalMinutes = 0;
                    foreach (var pair in groups)
                    {
                        long pallets = pair.Value.Pallets;
                        long trips = pallets / capacity.Value;
                        if (pallets % capacity.Value != 0) trips++;
                        long minutes = trips * pair.Value.Rate;
                        totalTrips += trips;
                        totalMinutes += minutes;
                        zones.Add(new Zone(pair.Key, pallets, trips, minutes));
                    }
                    return new Result(zones, totalTrips, totalMinutes);
                }
            }
            catch (OverflowException)
            {
                return new Result(Status.Overflow);
            }
        }
    }
}
