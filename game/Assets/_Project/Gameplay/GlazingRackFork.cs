using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackFork
    {
        public enum Status { InvalidInput, Unknown, Incompatible, OutOfReach, OverCapacity, Accepted }

        public readonly struct Limit
        {
            public readonly long ReachMm;
            public readonly long CapacityG;

            public Limit(long reachMm, long capacityG)
            {
                ReachMm = reachMm;
                CapacityG = capacityG;
            }
        }

        // Zero reach is valid. Strict ordering makes the selected limit unique.
        public static (Status Status, Limit? Plan) Check(string rackId, long reachMm,
            long grossG, IReadOnlyList<Limit> limits, CargoFit.Feature? declared)
        {
            if (string.IsNullOrWhiteSpace(rackId) || reachMm < 0 || grossG <= 0 ||
                limits == null || limits.Count == 0)
                return (Status.InvalidInput, null);

            Limit? selected = null;
            Limit previous = default;
            for (int i = 0; i < limits.Count; i++)
            {
                Limit row = limits[i];
                if (row.ReachMm < 0 || row.CapacityG <= 0 ||
                    (i > 0 && (row.ReachMm <= previous.ReachMm || row.CapacityG >= previous.CapacityG)))
                    return (Status.InvalidInput, null);

                // Keep validating the table even after finding the first match.
                if (!selected.HasValue && row.ReachMm >= reachMm)
                    selected = row;
                previous = row;
            }

            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null);
            if (!selected.HasValue)
                return (Status.OutOfReach, null);
            if (grossG > selected.Value.CapacityG)
                return (Status.OverCapacity, null);

            return (Status.Accepted, selected);
        }
    }
}
