using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9102: hall selection for event hire. Among the halls that fit all tables
    // and chairs (required area = sum of piece footprints from the data), pick the
    // one with the smallest unused area after subtracting the service zone.
    // Units: counts in pieces (sztuki), areas in cm^2. Available == required fits.
    public static class EventHireHall
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Selected }

        // One equipment line (tables or chairs): Count pieces of AreaCm2 each.
        public readonly struct Item
        {
            public readonly int Count;
            public readonly long AreaCm2;

            public Item(int count, long areaCm2)
            {
                Count = count;
                AreaCm2 = areaCm2;
            }
        }

        public readonly struct Hall
        {
            public readonly string Id;
            public readonly long AreaCm2;        // gross hall area
            public readonly long ServiceAreaCm2; // service zone subtracted before fitting

            public Hall(string id, long areaCm2, long serviceAreaCm2)
            {
                Id = id;
                AreaCm2 = areaCm2;
                ServiceAreaCm2 = serviceAreaCm2;
            }
        }

        public readonly struct Selection
        {
            public readonly string HallId;
            public readonly long RequiredCm2;  // sum of item footprints
            public readonly long AvailableCm2; // hall area minus service zone
            public readonly long UnusedCm2;    // available - required, always >= 0 here

            internal Selection(string hallId, long requiredCm2, long availableCm2, long unusedCm2)
            {
                HallId = hallId;
                RequiredCm2 = requiredCm2;
                AvailableCm2 = availableCm2;
                UnusedCm2 = unusedCm2;
            }
        }

        // Read-only gate first: Unknown/Incompatible return the verdict without a
        // result. Input lists are never mutated and are scanned in given order;
        // remaining ties are broken by ordinal hall ID. Invalid data is reported
        // separately from a compatible call with no fitting hall.
        public static (Status Status, Selection? Selected) Choose(
            CargoFit.Feature? declared, IReadOnlyList<Item> items, IReadOnlyList<Hall> halls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null);

            if (items == null || halls == null || items.Count == 0)
                return (Status.InvalidData, null);

            long required;
            try
            {
                checked
                {
                    required = 0;
                    foreach (var item in items)
                    {
                        if (item.Count < 0 || item.AreaCm2 <= 0)
                            return (Status.InvalidData, null);
                        required += checked(item.Count * item.AreaCm2);
                    }
                }
            }
            catch (OverflowException)
            {
                return (Status.InvalidData, null);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            Selection? best = null;
            long bestUnused = 0;
            foreach (var hall in halls)
            {
                if (string.IsNullOrWhiteSpace(hall.Id) || !seen.Add(hall.Id))
                    return (Status.InvalidData, null);
                if (hall.AreaCm2 <= 0 || hall.ServiceAreaCm2 < 0 ||
                    hall.ServiceAreaCm2 > hall.AreaCm2)
                    return (Status.InvalidData, null);

                // Subtraction cannot overflow: 0 <= service <= area, area > 0.
                long available = hall.AreaCm2 - hall.ServiceAreaCm2;
                // Boundary: equality of available and required area is enough.
                if (available < required) continue;

                long unused = available - required; // available >= required >= 0
                if (!best.HasValue || unused < bestUnused ||
                    (unused == bestUnused &&
                     string.CompareOrdinal(hall.Id, best.Value.HallId) < 0))
                {
                    best = new Selection(hall.Id, required, available, unused);
                    bestUnused = unused;
                }
            }

            return best.HasValue
                ? (Status.Selected, best)
                : (Status.NoSolution, null);
        }
    }
}
