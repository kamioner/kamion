using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueLaneRelease
    {
        public readonly struct Delivery
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly IReadOnlyList<(string Lane, string Category, long Units)> Lines;

            public Delivery(string id, long minute, params (string Lane, string Category, long Units)[] lines)
            {
                Id = id;
                Minute = minute;
                Lines = lines;
            }
        }

        public readonly struct LaneResult
        {
            public readonly string Lane;
            public readonly long? ReadyMinute;
            public readonly IReadOnlyList<string> Missing;

            internal LaneResult(string lane, long? readyMinute, IReadOnlyList<string> missing)
            {
                Lane = lane;
                ReadyMinute = readyMinute;
                Missing = missing;
            }
        }

        private sealed class Progress
        {
            internal readonly SortedDictionary<string, long> Required = new SortedDictionary<string, long>(StringComparer.Ordinal);
            internal readonly Dictionary<string, long> Received = new Dictionary<string, long>(StringComparer.Ordinal);
            internal long? ReadyMinute;
            internal int Completed;
        }

        // Requirements define the lane/category pairs. Invalid input throws, shortages yield a null minute.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<LaneResult> Lanes) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Lane, string Category, long Units)> requirements,
            IReadOnlyList<Delivery> deliveries)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (requirements == null || requirements.Count == 0)
                throw new ArgumentException("Expected lane requirements.", nameof(requirements));
            if (deliveries == null) throw new ArgumentNullException(nameof(deliveries));

            var lanes = new SortedDictionary<string, Progress>(StringComparer.Ordinal);
            foreach (var item in requirements)
            {
                ValidateLine(item);
                if (!lanes.TryGetValue(item.Lane, out var lane))
                    lanes.Add(item.Lane, lane = new Progress());
                lane.Required.Add(item.Category, item.Units);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var delivery in deliveries)
            {
                if (string.IsNullOrWhiteSpace(delivery.Id) || !ids.Add(delivery.Id) ||
                    delivery.Minute < previous || delivery.Lines == null || delivery.Lines.Count == 0)
                    throw new ArgumentException("Invalid delivery or chronological order.", nameof(deliveries));
                previous = delivery.Minute;
                foreach (var line in delivery.Lines)
                {
                    ValidateLine(line);
                    if (!lanes.TryGetValue(line.Lane, out var lane) ||
                        !lane.Required.TryGetValue(line.Category, out long target))
                        throw new ArgumentException("Unknown lane/category pair.", nameof(deliveries));

                    lane.Received.TryGetValue(line.Category, out long before);
                    long after = checked(before + line.Units);
                    lane.Received[line.Category] = after;
                    if (before < target && after >= target && ++lane.Completed == lane.Required.Count)
                        lane.ReadyMinute = delivery.Minute;
                }
            }

            var result = new List<LaneResult>(lanes.Count);
            foreach (var pair in lanes)
            {
                var missing = new List<string>();
                foreach (var need in pair.Value.Required)
                {
                    pair.Value.Received.TryGetValue(need.Key, out long received);
                    if (received < need.Value) missing.Add(need.Key);
                }
                result.Add(new LaneResult(pair.Key, pair.Value.ReadyMinute, missing.AsReadOnly()));
            }
            return (verdict, result.AsReadOnly());
        }

        private static void ValidateLine((string Lane, string Category, long Units) line)
        {
            if (string.IsNullOrWhiteSpace(line.Lane) || string.IsNullOrWhiteSpace(line.Category) || line.Units <= 0)
                throw new ArgumentException("Expected lane, category and positive units.");
        }
    }
}
