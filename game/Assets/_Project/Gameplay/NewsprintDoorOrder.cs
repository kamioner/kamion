using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintDoorOrder
    {
        public enum Verdict { Unknown, Incompatible, InvalidData, Clear, Blocked }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StopId;

            public Pallet(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        // Both lists are ordered. Stop IDs identify visits, including repeat visits to one point.
        public static (Verdict Status, string BlockedId, string BlockerId) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stopIds, IReadOnlyList<Pallet> fromDoor)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return (Verdict.Unknown, null, null);
            if (fit != CargoFit.Verdict.Compatible) return (Verdict.Incompatible, null, null);

            if (stopIds == null || stopIds.Count == 0 || fromDoor == null || fromDoor.Count == 0)
                return (Verdict.InvalidData, null, null);

            var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stopIds.Count; i++)
            {
                string stop = stopIds[i];
                if (string.IsNullOrWhiteSpace(stop) || !ranks.TryAdd(stop, i))
                    return (Verdict.InvalidData, null, null);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int previousRank = -1;
            string previousId = null;
            string blocked = null;
            string blocker = null;
            foreach (var pallet in fromDoor)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !seen.Add(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.StopId) || !ranks.TryGetValue(pallet.StopId, out int rank))
                    return (Verdict.InvalidData, null, null);

                // Until the first decrease the prefix is sorted, so the neighbour is
                // the nearest blocker. Still validate the rest of the line.
                if (blocked == null && previousRank > rank)
                {
                    blocked = pallet.Id;
                    blocker = previousId;
                }
                previousRank = rank;
                previousId = pallet.Id;
            }

            return (blocked == null ? Verdict.Clear : Verdict.Blocked, blocked, blocker);
        }
    }
}
