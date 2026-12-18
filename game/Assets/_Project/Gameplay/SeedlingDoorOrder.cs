using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingDoorOrder
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string RecipientId;

            public Pallet(string id, string recipientId)
            {
                Id = id;
                RecipientId = recipientId;
            }
        }

        public sealed class Result
        {
            // Null means the entire route can be unloaded in order.
            public string FirstBlockedStopId { get; }
            public IReadOnlyList<string> BlockingPalletIds { get; }

            internal Result(string stopId, IReadOnlyList<string> blockers)
            {
                FirstBlockedStopId = stopId;
                BlockingPalletIds = blockers;
            }
        }

        // Each stop is identified by its recipient. Only Compatible yields a result.
        public static (CargoFit.Verdict Status, Result Operation) Check(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> fromDoor, IReadOnlyList<string> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (fromDoor == null) throw new ArgumentNullException(nameof(fromDoor));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop) || !last.TryAdd(stop, -1))
                    throw new ArgumentException("Expected unique nonblank stop IDs.", nameof(stops));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fromDoor.Count; i++)
            {
                Pallet pallet = fromDoor[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique nonblank pallet IDs.", nameof(fromDoor));
                if (string.IsNullOrWhiteSpace(pallet.RecipientId) || !last.ContainsKey(pallet.RecipientId))
                    throw new ArgumentException("Expected a recipient on the route.", nameof(fromDoor));
                last[pallet.RecipientId] = i;
            }

            // Until the first obstruction, every delivery removes a contiguous prefix.
            int door = 0;
            foreach (string stop in stops)
            {
                int end = last[stop];
                if (end < 0) continue;

                var blockers = new List<string>();
                for (int i = door; i < end; i++)
                    if (fromDoor[i].RecipientId != stop) blockers.Add(fromDoor[i].Id);

                if (blockers.Count > 0)
                    return (fit.Status, new Result(stop, blockers.AsReadOnly()));
                door = checked(end + 1);
            }
            return (fit.Status, new Result(null, Array.Empty<string>()));
        }
    }
}
