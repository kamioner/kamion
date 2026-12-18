using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakLanding
    {
        public readonly struct Stay
        {
            public readonly string BoatId;
            public readonly long ArrivalMinute;
            public readonly long PickupMinute;

            public Stay(string boatId, long arrivalMinute, long pickupMinute)
            {
                BoatId = boatId;
                ArrivalMinute = arrivalMinute;
                PickupMinute = pickupMinute;
            }
        }

        public sealed class Plan
        {
            public int PeakOccupancy { get; }
            public int MissingPlaces { get; }
            public IReadOnlyList<(long StartMinute, long EndMinute)> OverCapacity { get; }

            internal Plan(int peak, int capacity, List<(long, long)> intervals)
            {
                PeakOccupancy = peak;
                MissingPlaces = Math.Max(0, peak - capacity);
                OverCapacity = intervals.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Plan Plan) Evaluate(
            CargoFit.Feature? declared, int capacity, IReadOnlyList<Stay> stays)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (stays == null) throw new ArgumentNullException(nameof(stays));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var changes = new SortedDictionary<long, int>();
            foreach (var stay in stays)
            {
                if (string.IsNullOrWhiteSpace(stay.BoatId) || !ids.Add(stay.BoatId))
                    throw new ArgumentException("Expected a unique boat ID.", nameof(stays));
                if (stay.ArrivalMinute < 0 || stay.PickupMinute < stay.ArrivalMinute)
                    throw new ArgumentOutOfRangeException(nameof(stays));
                if (stay.ArrivalMinute == stay.PickupMinute) continue;

                changes.TryGetValue(stay.ArrivalMinute, out int arrivals);
                changes[stay.ArrivalMinute] = checked(arrivals + 1);
                changes.TryGetValue(stay.PickupMinute, out int pickups);
                changes[stay.PickupMinute] = checked(pickups - 1);
            }

            // Only the net count after pickups and arrivals occupies [minute, next).
            // A continuous overload stays open even when all boats are replaced.
            var intervals = new List<(long, long)>();
            int count = 0, peak = 0;
            long start = 0;
            foreach (var change in changes)
            {
                int next = checked(count + change.Value);
                if (count <= capacity && next > capacity) start = change.Key;
                if (count > capacity && next <= capacity) intervals.Add((start, change.Key));
                count = next;
                peak = Math.Max(peak, count);
            }
            return (status, new Plan(peak, capacity, intervals));
        }
    }
}
