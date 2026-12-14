using System;
using System.Collections.Generic;
using Game.World.Streaming;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>One directed portal at a time. The host supplies fixed-step axle samples
    /// and holds the destination scene until Released. No trip or destination required.</summary>
    public sealed class BranchCrossing : MonoBehaviour
    {
        readonly BranchDemand demand = new BranchDemand();
        TileGraph graph;
        AxleResidency axes;
        NavStreamFollower follower;
        Collider barrier, ground;
        BranchDemand.Request pending, held;
        int source, target = -1;
        bool cancelling;

        public event Action<BranchDemand.Request> Released;
        public double? CollisionReadyAt { get; private set; }
        public double? OpenedAt { get; private set; }
        public double? LastAxleAt { get; private set; }
        public string Current => graph.Tiles[source].id;

        // The initial tile belongs to the follower's streamer.
        public void Init(TileGraph tiles, NavStreamFollower owner)
        {
            if (graph != null) throw new InvalidOperationException();
            source = tiles.IndexOf(owner.CurrentTile);
            if (source < 0) throw new ArgumentException(nameof(owner));
            follower = owner;
            graph = tiles;
            axes = new AxleResidency(graph);
        }

        public BranchDemand.Request Approach(int portal, Collider blocker)
        {
            if (target >= 0 || !isActiveAndEnabled || !blocker || blocker.isTrigger ||
                portal < 0 || portal >= graph.Portals.Length) return null;
            var link = graph.Portals[portal];
            int next = graph.IndexOf(link.to);
            if (link.from != Current || next < 0 || next == source) return null;

            barrier = blocker;
            barrier.enabled = true;
            CollisionReadyAt = OpenedAt = LastAxleAt = null;
            target = next;
            demand.Select(link.to);
            demand.TryStart(out pending);
            return pending;
        }

        static bool Solid(Collider surface) => surface && surface.enabled &&
            surface.gameObject.activeInHierarchy && !surface.isTrigger;

        // A missing scene is reported as null. Only the matching load may arm this gate.
        public bool Loaded(BranchDemand.Request request, Collider surface, double now)
        {
            if (request == null || request != pending || CollisionReadyAt.HasValue) return false;
            if (!Solid(surface) || surface == barrier)
            {
                Cancel();
                return false;
            }
            if (!demand.Complete(request, true)) return false;
            ground = surface;
            CollisionReadyAt = now;
            return true;
        }

        public void Sample(double now, IReadOnlyList<(double x, double y)> tractor,
                           IReadOnlyList<(double x, double y)> trailer = null)
        {
            if (target < 0 || tractor == null || tractor.Count == 0) return;
            axes.Update(tractor, trailer);
            if (!OpenedAt.HasValue)
            {
                if (!CollisionReadyAt.HasValue || now <= CollisionReadyAt.Value ||
                    !axes.IsProtected(source) || follower.CurrentTile != Current) return;
                if (!Solid(ground) || !Solid(barrier)) { Cancel(); return; }
                barrier.enabled = false;
                OpenedAt = now;
                return;
            }

            if (!Solid(ground) && barrier) { barrier.enabled = true; cancelling = true; }
            if (axes.IsProtected(source))
            {
                if (cancelling && !axes.IsProtected(target)) Close();
                return;
            }
            if (graph.TileAt(tractor[0].x, tractor[0].y) != target || now <= OpenedAt.Value) return;

            LastAxleAt = now;
            source = target;
            var old = held;
            held = pending;
            pending = null;
            Close();
            Release(old);
        }

        public void Cancel()
        {
            if (target < 0) return;
            // Do not put a blocker through the trailer. Finish or reverse first.
            if (OpenedAt.HasValue && axes.IsProtected(target)) cancelling = true;
            else Close();
        }

        void Release(BranchDemand.Request request)
        {
            if (request == null) return;
            demand.Evict(request.Id);
            Released?.Invoke(request);
        }

        void Close()
        {
            if (barrier) barrier.enabled = true;
            target = -1;
            cancelling = false;
            ground = barrier = null;
            demand.Select();
            var unused = pending;
            pending = null;
            if (unused != null) demand.Complete(unused, false);
            Release(unused);
        }

        void OnDisable() => Cancel();

        void OnDestroy()
        {
            Close();
            Release(held);
        }
    }
}
