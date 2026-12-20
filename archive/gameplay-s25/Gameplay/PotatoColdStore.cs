using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoColdStore
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSpace, Reserved }

        public readonly struct Chamber
        {
            public readonly string Id;
            // Null for an empty chamber. Reservations alone also bind the variety.
            public readonly string VarietyId;
            public readonly int Capacity, Occupied, Reserved;

            public Chamber(string id, string varietyId, int capacity, int occupied, int reserved)
            {
                Id = id;
                VarietyId = varietyId;
                Capacity = capacity;
                Occupied = occupied;
                Reserved = reserved;
            }
        }

        public static (Status Outcome, string ChamberId, int? FreeAfter) Reserve(
            CargoFit.Feature? declared, string varietyId, int pallets, IReadOnlyList<Chamber> chambers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown, null, null);

            if (string.IsNullOrWhiteSpace(varietyId) || pallets <= 0 || chambers == null)
                return (Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            int bestFree = int.MaxValue;
            foreach (var chamber in chambers)
            {
                bool empty = chamber.Occupied == 0 && chamber.Reserved == 0;
                if (string.IsNullOrWhiteSpace(chamber.Id) || !ids.Add(chamber.Id) ||
                    chamber.Capacity <= 0 || chamber.Occupied < 0 || chamber.Reserved < 0 ||
                    chamber.Reserved > chamber.Capacity - chamber.Occupied ||
                    (empty ? chamber.VarietyId != null : string.IsNullOrWhiteSpace(chamber.VarietyId)))
                    return (Status.InvalidData, null, null);

                if (!empty && chamber.VarietyId != varietyId) continue;

                int free = chamber.Capacity - chamber.Occupied - chamber.Reserved - pallets;
                if (free < 0) continue;
                if (free < bestFree || (free == bestFree && string.CompareOrdinal(chamber.Id, bestId) < 0))
                {
                    bestFree = free;
                    bestId = chamber.Id;
                }
            }

            if (bestId == null) return (Status.NoSpace, null, null);
            return (Status.Reserved, bestId, bestFree);
        }
    }
}
