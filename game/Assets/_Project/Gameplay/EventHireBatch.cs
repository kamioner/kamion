using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9105 partial load: from the queue of whole pallets take the longest initial
    // fragment that fits both the mass limit (grams) and the places limit (pieces,
    // one place per whole pallet). A pallet that does not fit stops the load; later,
    // lighter pallets are never skipped in its place.
    public static class EventHireBatch
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public enum StopReason { EndOfQueue, MassLimit, PlacesLimit }

        public readonly struct Result
        {
            // Queue indices [0, Count) are loaded, in queue order. Count also locates the first rejection.
            public readonly int Count;
            public readonly long MassG;
            public readonly StopReason Reason;
            // Both limits are echoed so the stop reason can be audited against the request.
            public readonly long MassLimitG;
            public readonly int PlacesLimit;
            public readonly IReadOnlyList<string> LoadedIds;

            internal Result(int count, long massG, StopReason reason,
                long massLimitG, int placesLimit, List<string> loadedIds)
            {
                Count = count;
                MassG = massG;
                Reason = reason;
                MassLimitG = massLimitG;
                PlacesLimit = placesLimit;
                LoadedIds = loadedIds.ToArray();
            }
        }

        // Validate even the unused suffix so invalid data cannot look like a blocked load.
        public static (CargoFit.Verdict Status, Result? Load) Plan(
            CargoFit.Feature? declared, long massLimitG, int placesLimit, IReadOnlyList<Pallet> queue)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (massLimitG < 0) throw new ArgumentOutOfRangeException(nameof(massLimitG));
            if (placesLimit < 0) throw new ArgumentOutOfRangeException(nameof(placesLimit));
            if (queue == null) throw new ArgumentNullException(nameof(queue));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var loaded = new List<string>();
            long massG = 0;
            var reason = StopReason.EndOfQueue;
            foreach (var pallet in queue)
            {
                RequireId(pallet.Id, nameof(queue));
                if (!ids.Add(pallet.Id))
                    throw new ArgumentException("Duplicate pallet ID.", nameof(queue));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Mass must be positive.");

                if (reason != StopReason.EndOfQueue) continue;
                // Mass is checked first: a pallet exceeding both limits reports MassLimit.
                // Compare remaining capacity before adding to avoid overflow.
                if (pallet.MassG > massLimitG - massG)
                    reason = StopReason.MassLimit;
                else if (loaded.Count >= placesLimit)
                    reason = StopReason.PlacesLimit;
                else
                {
                    massG += pallet.MassG;
                    loaded.Add(pallet.Id);
                }
            }
            return (status, new Result(loaded.Count, massG, reason, massLimitG, placesLimit, loaded));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", parameter);
        }
    }
}
