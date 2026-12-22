using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    // One directed lane at a confirmed level. Reuse the sampled centreline
    // across ticks and query every candidate lane against the same snapshot.
    public sealed class TrafficPlayer
    {
        public readonly struct Occupancy
        {
            public readonly float Tractor, Trailer;
            public float Nearest => Mathf.Min(Tractor, Trailer);
            internal Occupancy(float tractor, float trailer)
            {
                Tractor = tractor;
                Trailer = trailer;
            }

            // FreeExit is refreshed by the session before each conflict resolution.
            public void LimitExit(TrafficConflict.Request request, float exitStation)
            {
                request.FreeExit = Mathf.Min(request.FreeExit, Mathf.Max(0, Nearest - exitStation));
            }
        }

        readonly struct Strip
        {
            readonly Vector2 origin, along, across;
            public readonly float end;
            readonly float start, halfWidth;

            public Strip(Vector2 a, Vector2 b, float s0, float s1, float width)
            {
                origin = a;
                float length = lengthMetres = Vector2.Distance(a, b);
                if (!(length > 0) || !float.IsFinite(length)) throw new ArgumentException("Invalid lane chord");
                along = (b - a) / length;
                across = new Vector2(-along.y, along.x);
                start = s0;
                end = s1;
                halfWidth = width / 2;
            }

            Vector2 Local(Vector2 point)
            {
                Vector2 delta = point - origin;
                return new Vector2(Vector2.Dot(delta, across), Vector2.Dot(delta, along));
            }

            // Clip each edge to the lateral bounds. A crossing can have all
            // four corners outside the lane, particularly when reversing.
            void Edge(Vector2 a, Vector2 b, ref float min, ref float max)
            {
                if (a.x > b.x) (a, b) = (b, a);
                if (b.x < -halfWidth || a.x > halfWidth) return;
                float lo = a.x < -halfWidth ? Mathf.Lerp(a.y, b.y, (-halfWidth - a.x) / (b.x - a.x)) : a.y;
                float hi = b.x > halfWidth ? Mathf.Lerp(a.y, b.y, (halfWidth - a.x) / (b.x - a.x)) : b.y;
                min = Mathf.Min(min, Mathf.Min(lo, hi));
                max = Mathf.Max(max, Mathf.Max(lo, hi));
            }

            public float Rear(TrafficProfiles.Body box, float from)
            {
                var a = Local(box.Rear - box.HalfWidth);
                var b = Local(box.Rear + box.HalfWidth);
                var c = Local(box.Front + box.HalfWidth);
                var d = Local(box.Front - box.HalfWidth);
                float min = float.PositiveInfinity, max = float.NegativeInfinity;
                Edge(a, b, ref min, ref max);
                Edge(b, c, ref min, ref max);
                Edge(c, d, ref min, ref max);
                Edge(d, a, ref min, ref max);
                if (max < 0 || min > lengthMetres) return float.PositiveInfinity;
                float scale = (end - start) / lengthMetres;
                return start + max * scale < from ? float.PositiveInfinity : Mathf.Max(start, start + min * scale);
            }
            readonly float lengthMetres;
        }

        readonly Strip[] strips;

        public TrafficPlayer(TrafficBody.IAxis axis, float start, float end, float width, int segments)
        {
            if (axis == null) throw new ArgumentNullException(nameof(axis));
            if (!(end > start) || !(width > 0) || !float.IsFinite(width) || segments < 1)
                throw new ArgumentOutOfRangeException();
            strips = new Strip[segments];
            float s = start;
            for (int i = 0; i < segments; i++)
            {
                float next = Mathf.Lerp(start, end, (i + 1f) / segments);
                strips[i] = new Strip(axis.Point(s), axis.Point(next), s, next, width);
                s = next;
            }
        }

        public Occupancy Project(TrafficProfiles.Outline rig, float from)
        {
            float tractor = float.PositiveInfinity, trailer = float.PositiveInfinity;
            foreach (var strip in strips)
            {
                if (strip.end < from) continue;
                tractor = Mathf.Min(tractor, strip.Rear(rig.Lead, from));
                trailer = Mathf.Min(trailer, strip.Rear(rig.Tail, from));
            }
            return new Occupancy(tractor, trailer);
        }

        // Single application of forces. B-334 supplies the requested speed.
        public Occupancy Apply(TrafficProfiles.Outline rig, TrafficBody car, float requestedSpeed,
            float stopLine = float.PositiveInfinity)
        {
            car.Sample();
            var occupied = Project(rig, car.FrontStation);
            // The session fixed step (0.01 s), not the lab model tick: PhysX integrates 0.01 s per FixedUpdate.
            car.Apply(Time.fixedDeltaTime, requestedSpeed,
                Mathf.Min(stopLine, occupied.Nearest), (float)FollowingController.Clearance);
            return occupied;
        }
    }
}
