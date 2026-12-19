using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayLiftTrips
    {
        public readonly struct Cart
        {
            public string Id { get; }
            public long MassG { get; }

            public Cart(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        // Slots count carts only. The operator travels on every trip.
        // Invalid data throws ArgumentException. A blocked cart cancels the entire plan.
        public static (CargoFit.Verdict Status, IReadOnlyList<IReadOnlyList<Cart>> Trips, Cart? Blocked)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Cart> queue,
                long capacityG, int cartSlots, long operatorG)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            if (cartSlots <= 0) throw new ArgumentOutOfRangeException(nameof(cartSlots));
            if (operatorG <= 0) throw new ArgumentOutOfRangeException(nameof(operatorG));

            long payloadG = capacityG - operatorG;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Cart? blocked = null;
            foreach (var cart in queue)
            {
                if (string.IsNullOrWhiteSpace(cart.Id) || cart.Id != cart.Id.Trim() || !ids.Add(cart.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed cart IDs.", nameof(queue));
                if (cart.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Cart mass must be positive.");
                if (!blocked.HasValue && cart.MassG > payloadG)
                    blocked = cart;
            }
            if (blocked.HasValue) return (status, null, blocked);

            // Compare against remaining capacity to avoid adding unbounded masses.
            var trips = new List<IReadOnlyList<Cart>>();
            var group = new List<Cart>();
            long remainingG = payloadG;
            foreach (var cart in queue)
            {
                if (group.Count == cartSlots || cart.MassG > remainingG)
                {
                    trips.Add(group.AsReadOnly());
                    group = new List<Cart>();
                    remainingG = payloadG;
                }
                group.Add(cart);
                remainingG -= cart.MassG;
            }
            if (group.Count > 0) trips.Add(group.AsReadOnly());
            return (status, trips.AsReadOnly(), null);
        }
    }
}
