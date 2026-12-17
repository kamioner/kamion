using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainSilo
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        public readonly struct Silo
        {
            public readonly string Id;
            public readonly bool Active;
            public readonly IReadOnlyList<string> AcceptedGrains;
            public readonly long CapacityKg, StoredKg, ReservedKg;

            public Silo(string id, bool active, IReadOnlyList<string> acceptedGrains,
                long capacityKg, long storedKg, long reservedKg)
            {
                Id = id;
                Active = active;
                AcceptedGrains = acceptedGrains;
                CapacityKg = capacityKg;
                StoredKg = storedKg;
                ReservedKg = reservedKg;
            }
        }

        // Reservations are additional to stored grain. Only Selected carries a silo and free kg.
        public static (Outcome Status, string SiloId, long? RemainingKg) Select(
            CargoFit.Feature? declared, string grain, long deliveryKg, IReadOnlyList<Silo> silos)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (string.IsNullOrWhiteSpace(grain) || deliveryKg <= 0 || silos == null)
                return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestRemaining = long.MaxValue;
            foreach (var silo in silos)
            {
                // Check each subtraction before the next to avoid summing large masses.
                if (string.IsNullOrWhiteSpace(silo.Id) || !ids.Add(silo.Id) ||
                    silo.AcceptedGrains == null || silo.CapacityKg <= 0 ||
                    silo.StoredKg < 0 || silo.StoredKg > silo.CapacityKg ||
                    silo.ReservedKg < 0 || silo.ReservedKg > silo.CapacityKg - silo.StoredKg)
                    return (Outcome.InvalidInput, null, null);

                bool accepts = false;
                foreach (string accepted in silo.AcceptedGrains)
                {
                    if (string.IsNullOrWhiteSpace(accepted))
                        return (Outcome.InvalidInput, null, null);
                    accepts |= string.Equals(grain, accepted, StringComparison.Ordinal);
                }

                long free = silo.CapacityKg - silo.StoredKg - silo.ReservedKg;
                if (!silo.Active || !accepts || free < deliveryKg)
                    continue;

                long remaining = free - deliveryKg;
                if (remaining < bestRemaining ||
                    (remaining == bestRemaining && string.CompareOrdinal(silo.Id, bestId) < 0))
                {
                    bestId = silo.Id;
                    bestRemaining = remaining;
                }
            }

            if (bestId == null)
                return (Outcome.NoSolution, null, null);
            return (Outcome.Selected, bestId, bestRemaining);
        }
    }
}
