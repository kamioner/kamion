using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryReturnLoad
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, OverCapacity, Success }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Deliveries;
            public readonly IReadOnlyList<string> Pickups;

            public Stop(string id, IReadOnlyList<string> deliveries, IReadOnlyList<string> pickups)
            {
                Id = id;
                Deliveries = deliveries;
                Pickups = pickups;
            }
        }

        // Peak includes departure. OverCapacity with a null StopId means overload at departure.
        public static (Outcome Status, string StopId, int Excess, int Peak) Check(
            CargoFit.Feature? declared, int capacity, IReadOnlyList<string> initial,
            IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, 0, 0);

            var onboard = new HashSet<string>(StringComparer.Ordinal);
            if (capacity < 0 || stops == null || !Load(onboard, initial))
                return (Outcome.InvalidData, null, 0, 0);

            int peak = onboard.Count;
            if (peak > capacity)
                return (Outcome.OverCapacity, null, peak - capacity, 0);

            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.Deliveries == null)
                    return (Outcome.InvalidData, null, 0, 0);

                foreach (string id in stop.Deliveries)
                    if (!onboard.Remove(id))
                        return (Outcome.InvalidData, stop.Id, 0, 0);

                if (!Load(onboard, stop.Pickups))
                    return (Outcome.InvalidData, stop.Id, 0, 0);
                if (onboard.Count > capacity)
                    return (Outcome.OverCapacity, stop.Id, onboard.Count - capacity, 0);

                peak = Math.Max(peak, onboard.Count);
            }
            return (Outcome.Success, null, 0, peak);
        }

        private static bool Load(HashSet<string> onboard, IReadOnlyList<string> ids)
        {
            if (ids == null || ids.Count > int.MaxValue - onboard.Count)
                return false;

            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !onboard.Add(id))
                    return false;

            return true;
        }
    }
}
