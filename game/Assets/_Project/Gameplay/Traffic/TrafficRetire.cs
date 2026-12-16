using System;
using System.Collections.Generic;

namespace Game.Gameplay.Traffic
{
    // One instance per neighbour, called on the fixed-step thread. Each load
    // gets a fresh identity even when the map revision has not changed.
    public sealed class TrafficRetire
    {
        public sealed class Generation
        {
            internal readonly long Revision;
            internal Generation(long revision) => Revision = revision;
        }

        // Slots belong to the session. Their pool axis must be a local copy
        // of the safe approach, independent of the neighbour's graph.
        readonly Dictionary<TrafficPool.Slot, Generation> routes = new();
        Generation current;
        TrafficBay[] bays;
        Action detach;

        // AI-21 adapter closes inbound portals and drops their spatial indices.
        public Generation Attach(long revision, Action closeAndDetach, params TrafficBay[] tileBays)
        {
            if (current != null) throw new InvalidOperationException();
            if (tileBays == null || Array.Exists(tileBays, bay => bay == null))
                throw new ArgumentException(nameof(tileBays));
            detach = closeAndDetach ?? throw new ArgumentNullException(nameof(closeAndDetach));
            bays = tileBays;
            return current = new Generation(revision);
        }

        public bool IsOpen(Generation source) => source != null && source == current;

        // Register on approach. A retained body needs a matching map and a
        // fresh gap check before handing control back to the route driver.
        public bool TryRoute(Generation source, TrafficPool.Slot slot, bool gapClear)
        {
            if (!IsOpen(source) || !gapClear || slot == null || !slot.Active) return false;
            if (routes.TryGetValue(slot, out var previous) && previous.Revision != source.Revision)
                return false;
            routes[slot] = source;
            return true;
        }

        public bool Leave(Generation source, TrafficPool.Slot slot) =>
            IsOpen(source) && routes.TryGetValue(slot, out var owner) && owner == source &&
            routes.Remove(slot);

        public bool Unload(Generation source)
        {
            if (!IsOpen(source)) return false;
            current = null;
            var close = detach;
            detach = null;
            var oldBays = bays;
            bays = null;
            foreach (var bay in oldBays)
                bay.Cancel(bay.Owner); // A parked vehicle has already taken its place.
            close();
            return true;
        }

        // Until returned or rerouted, this is the slot's only driver.
        // safeBoundary includes braking distance and conflicts. The pool
        // additionally checks every camera, including the mirrors.
        public bool Step(Generation source, TrafficPool pool, TrafficPool.Slot slot,
            TrafficContact contact, bool safeBoundary, float dt)
        {
            if (IsOpen(source) || !routes.TryGetValue(slot, out var owner) || owner != source)
                return false;
            if (pool.TryReturn(slot, safeBoundary && (!contact || contact.ActivePairs == 0)))
            {
                routes.Remove(slot);
                return true;
            }
            if (slot.Near)
            {
                slot.Driver.Sample();
                slot.Driver.Apply(dt, 0, float.PositiveInfinity, 0);
            }
            else pool.AdvanceFar(slot, dt, 0);
            return false;
        }
    }
}
