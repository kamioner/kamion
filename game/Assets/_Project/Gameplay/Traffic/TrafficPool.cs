using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    // One lane and rigid profile per batch. The session partitions its tier cap
    // between batches and supplies gap/contact checks from the fixed-step snapshot.
    public sealed class TrafficPool
    {
        public const int LowMedium = 24, HighUltra = 48; // WORKING_VALUE, RUCH-AI
        public sealed class Slot
        {
            public readonly Rigidbody Body;
            public readonly TrafficBody Driver;
            public bool Active { get; internal set; }
            public bool Near { get; internal set; }
            public float Station { get; internal set; }
            public float Speed { get; internal set; }

            internal Slot(Rigidbody body, TrafficProfiles.Profile profile, TrafficBody.IAxis axis)
            {
                Body = body;
                Driver = new TrafficBody(body, profile, axis);
                Park();
            }

            internal void Park()
            {
                Body.linearVelocity = Body.angularVelocity = Vector3.zero;
                Body.gameObject.SetActive(false);
                Active = Near = false;
                Station = Speed = 0;
            }
        }

        readonly Slot[] slots;
        readonly TrafficBody.IAxis axis;
        readonly Camera[] views;
        readonly Plane[] planes = new Plane[6];
        readonly Vector3 size;
        readonly float centreY;
        public long Refused { get; private set; }
        public int Count { get; private set; }

        // Prewarm with distinct dynamic bodies, centred boxes, and all views including mirrors.
        public TrafficPool(Rigidbody[] bodies, TrafficProfiles.Profile profile,
            TrafficBody.IAxis lane, float heightAboveOrigin, params Camera[] cameras)
        {
            if (bodies.Length == 0 || bodies.Length > HighUltra || cameras.Length == 0)
                throw new ArgumentException();
            axis = lane;
            centreY = heightAboveOrigin;
            views = cameras;
            size = new Vector3(profile.Width, profile.Height, profile.Length);
            slots = new Slot[bodies.Length];
            for (int i = 0; i < slots.Length; ++i)
            {
                for (int j = 0; j < i; ++j)
                    if (bodies[i] == bodies[j]) throw new ArgumentException(nameof(bodies));
                slots[i] = new Slot(bodies[i], profile, lane);
            }
        }

        Vector3 Position(float s)
        {
            var p = axis.Point(s);
            return new Vector3(p.x, centreY, p.y);
        }

        Quaternion Rotation(float s) =>
            Quaternion.LookRotation(Position(s + size.z / 2) - Position(s - size.z / 2));

        bool Hidden(Vector3 centre, Quaternion rotation)
        {
            var box = new Bounds(centre, Vector3.zero);
            box.Encapsulate(centre + rotation * (size / 2));
            box.Encapsulate(centre + rotation * new Vector3(-size.x, size.y, size.z) / 2);
            box.extents = new Vector3(
                Mathf.Max(box.max.x - centre.x, centre.x - box.min.x),
                size.y / 2, Mathf.Max(box.max.z - centre.z, centre.z - box.min.z));
            box.center = centre;
            foreach (var view in views)
            {
                if (!view) return false;
                GeometryUtility.CalculateFrustumPlanes(view, planes);
                if (GeometryUtility.TestPlanesAABB(planes, box)) return false;
            }
            return true;
        }

        // Safe boundary means outside braking range, no conflicts or contacts.
        public bool TrySpawn(float station, float speed, bool safeBoundary, out Slot slot)
        {
            slot = null;
            if (safeBoundary && Count < slots.Length && Hidden(Position(station), Rotation(station)))
            {
                foreach (var candidate in slots)
                {
                    if (candidate.Active) continue;
                    slot = candidate;
                    slot.Active = true;
                    slot.Station = station;
                    slot.Speed = speed;
                    ++Count;
                    return true;
                }
            }
            ++Refused;
            return false;
        }

        public void AdvanceFar(Slot slot, float dt, float speed)
        {
            RequireActive(slot);
            if (slot.Near) throw new InvalidOperationException();
            slot.Station += dt * speed;
            slot.Speed = speed;
        }

        // Call before entering contact range. Hold the approach if the gap is blocked.
        public bool TryEnterNear(Slot slot, bool gapClear)
        {
            RequireActive(slot);
            if (slot.Near) return true;
            if (!gapClear) return false;
            var body = slot.Body;
            var rotation = Rotation(slot.Station);
            body.transform.SetPositionAndRotation(Position(slot.Station), rotation);
            body.gameObject.SetActive(true);
            body.angularVelocity = Vector3.zero;
            body.linearVelocity = rotation * Vector3.forward * slot.Speed;
            slot.Driver.Sample();
            slot.Near = true;
            return true;
        }

        public bool TryLeaveNear(Slot slot, bool safeBoundary)
        {
            RequireActive(slot);
            if (!slot.Near || !safeBoundary || !Hidden(slot.Body.position, slot.Body.rotation))
                return false;
            slot.Driver.Sample();
            float station = slot.Driver.Station, speed = slot.Driver.Speed;
            slot.Park();
            slot.Active = true;
            slot.Station = station;
            slot.Speed = speed;
            return true;
        }

        public bool TryReturn(Slot slot, bool safeBoundary)
        {
            RequireActive(slot);
            if (!safeBoundary || !(slot.Near ? Hidden(slot.Body.position, slot.Body.rotation)
                : Hidden(Position(slot.Station), Rotation(slot.Station)))) return false;
            if (slot.Near) slot.Park();
            slot.Active = false;
            slot.Station = slot.Speed = 0;
            --Count;
            return true;
        }

        void RequireActive(Slot slot)
        {
            if (slot == null || !slot.Active || Array.IndexOf(slots, slot) < 0)
                throw new InvalidOperationException();
        }
    }
}
