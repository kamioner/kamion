using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressBatch
    {
        public enum Status { Unknown, Incompatible, InvalidData, Success }

        public readonly struct Lot
        {
            public readonly string Id, OwnerId;
            public Lot(string id, string ownerId) => (Id, OwnerId) = (id, ownerId);
        }

        public readonly struct Delivery
        {
            public readonly string LotId;
            public readonly long Kg;
            public Delivery(string lotId, long kg) => (LotId, Kg) = (lotId, kg);
        }

        public readonly struct Allocation
        {
            public readonly long BatchNumber, Kg;
            public readonly string OwnerId, LotId;
            public readonly int DeliveryIndex;

            internal Allocation(long batch, string owner, string lot, int index, long kg)
            {
                BatchNumber = batch;
                OwnerId = owner;
                LotId = lot;
                DeliveryIndex = index;
                Kg = kg;
            }
        }

        // Delivery order is authoritative. Repeated events have distinct zero-based indices.
        public static (Status Outcome, IEnumerable<Allocation> Allocations) Plan(
            CargoFit.Feature? declared, long capacityKg, IReadOnlyList<Lot> lots,
            IReadOnlyList<Delivery> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<Allocation>();
            if (fit == CargoFit.Verdict.Unknown) return (Status.Unknown, empty);
            if (fit != CargoFit.Verdict.Compatible) return (Status.Incompatible, empty);
            if (capacityKg <= 0 || lots == null || deliveries == null)
                return (Status.InvalidData, empty);

            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || string.IsNullOrWhiteSpace(lot.OwnerId)
                    || !owners.TryAdd(lot.Id, lot.OwnerId))
                    return (Status.InvalidData, empty);
            }

            var snapshot = new Delivery[deliveries.Count];
            long total = 0;
            for (int i = 0; i < snapshot.Length; i++)
            {
                var item = deliveries[i];
                if (string.IsNullOrWhiteSpace(item.LotId) || !owners.ContainsKey(item.LotId)
                    || item.Kg <= 0 || item.Kg > long.MaxValue - total)
                    return (Status.InvalidData, empty);
                total += item.Kg;
                snapshot[i] = item;
            }
            return (Status.Success, Split(capacityKg, owners, snapshot));
        }

        // Stream large splits. Each new batch consumes at least 1 kg, so its
        // one-based number cannot exceed the validated total mass.
        private static IEnumerable<Allocation> Split(long capacity, Dictionary<string, string> owners,
            Delivery[] deliveries)
        {
            long batch = 0, space = 0;
            string currentOwner = null;
            for (int i = 0; i < deliveries.Length; i++)
            {
                var item = deliveries[i];
                string owner = owners[item.LotId];
                if (!string.Equals(owner, currentOwner, StringComparison.Ordinal))
                {
                    currentOwner = owner;
                    space = 0;
                }
                long remaining = item.Kg;
                while (remaining > 0)
                {
                    if (space == 0)
                    {
                        batch++;
                        space = capacity;
                    }
                    long kg = Math.Min(space, remaining);
                    yield return new Allocation(batch, owner, item.LotId, i, kg);
                    remaining -= kg;
                    space -= kg;
                }
            }
        }
    }
}
