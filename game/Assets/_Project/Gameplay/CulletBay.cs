using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletBay
    {
        public enum Outcome { Blocked, InvalidData, NoFit, Selected }

        // An empty bay has zero mass and no colour (null).
        public readonly struct Bay
        {
            public readonly string Id;
            public readonly long CapacityG;
            public readonly long StoredG;
            public readonly string ColorId;

            public Bay(string id, long capacityG, long storedG = 0, string colorId = null)
            {
                Id = id;
                CapacityG = capacityG;
                StoredG = storedG;
                ColorId = colorId;
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, string BayId, long? FreeAfterG)
            Select(CargoFit.Feature? declared, string colorId, long loadG, IReadOnlyList<Bay> bays)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null, null);
            if (!ValidId(colorId) || loadG <= 0 || bays == null)
                return (verdict, Outcome.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            bool bestEmpty = false;
            long bestFree = 0;
            foreach (var bay in bays)
            {
                bool empty = bay.StoredG == 0;
                if (!ValidId(bay.Id) || !ids.Add(bay.Id) || bay.CapacityG <= 0 ||
                    bay.StoredG < 0 || bay.StoredG > bay.CapacityG ||
                    (empty ? bay.ColorId != null : !ValidId(bay.ColorId)))
                    return (verdict, Outcome.InvalidData, null, null);

                if (!empty && bay.ColorId != colorId) continue;
                // Subtract bounded masses instead of adding a potentially oversized load.
                long free = bay.CapacityG - bay.StoredG;
                if (free < loadG) continue;
                long after = free - loadG;
                if (bestId == null || (bestEmpty && !empty) ||
                    (empty == bestEmpty && (after < bestFree ||
                        (after == bestFree && string.CompareOrdinal(bay.Id, bestId) < 0))))
                {
                    bestId = bay.Id;
                    bestEmpty = empty;
                    bestFree = after;
                }
            }

            if (bestId == null) return (verdict, Outcome.NoFit, null, null);
            return (verdict, Outcome.Selected, bestId, bestFree);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
