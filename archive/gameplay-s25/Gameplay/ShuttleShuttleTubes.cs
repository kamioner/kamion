using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleShuttleTubes
    {
        public readonly struct Line
        {
            public readonly string HallId, ClassId;
            public readonly long Demand, Tubes, Surplus;

            internal Line(string hallId, string classId, long demand, long capacity)
            {
                HallId = hallId;
                ClassId = classId;
                Demand = demand;
                // Avoid both demand + capacity - 1 and tubes * capacity at long.MaxValue.
                long remainder = demand % capacity;
                Tubes = demand / capacity + (remainder == 0 ? 0 : 1);
                Surplus = remainder == 0 ? 0 : capacity - remainder;
            }
        }

        // Invalid scenario data throws ArgumentException. Only compatible cargo has lines.
        public static (CargoFit.Verdict Status, IReadOnlyList<Line> Lines) Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<string> halls,
            IReadOnlyList<(string Id, long Capacity)> classes,
            IReadOnlyList<(string Id, string HallId, string ClassId, long Demand)> matches)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (halls == null) throw new ArgumentNullException(nameof(halls));
            if (classes == null) throw new ArgumentNullException(nameof(classes));
            if (matches == null) throw new ArgumentNullException(nameof(matches));

            var hallIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string hall in halls)
                if (string.IsNullOrWhiteSpace(hall) || !hallIds.Add(hall))
                    throw new ArgumentException("Expected unique hall IDs.", nameof(halls));

            var capacities = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in classes)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Capacity <= 0 ||
                    capacities.ContainsKey(item.Id))
                    throw new ArgumentException("Expected unique class IDs and positive capacities.", nameof(classes));
                capacities.Add(item.Id, item.Capacity);
            }

            var matchIds = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(string Hall, string Class), long>();
            foreach (var match in matches)
            {
                if (string.IsNullOrWhiteSpace(match.Id) || !matchIds.Add(match.Id) ||
                    !hallIds.Contains(match.HallId) || match.ClassId == null ||
                    !capacities.ContainsKey(match.ClassId) || match.Demand < 0)
                    throw new ArgumentException("Invalid match ID, hall, class or demand.", nameof(matches));

                var key = (match.HallId, match.ClassId);
                totals.TryGetValue(key, out long previous);
                if (match.Demand > long.MaxValue - previous)
                    throw new ArgumentException("Demand exceeds Int64 range.", nameof(matches));
                totals[key] = previous + match.Demand;
            }

            var lines = new List<Line>(totals.Count);
            foreach (var pair in totals)
                lines.Add(new Line(pair.Key.Hall, pair.Key.Class, pair.Value, capacities[pair.Key.Class]));
            lines.Sort((a, b) =>
            {
                int hall = string.CompareOrdinal(a.HallId, b.HallId);
                return hall != 0 ? hall : string.CompareOrdinal(a.ClassId, b.ClassId);
            });
            return (status, lines.AsReadOnly());
        }
    }
}
