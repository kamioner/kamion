using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Called after VehicleBody's fixed step. Neither the predicted path nor the camera drives these points.</summary>
    public sealed class DockTrailRecorder
    {
        public readonly DockTrail Trail = new DockTrail();
        readonly RaycastHit[] hits = new RaycastHit[16];
        TrailerModel model;
        WheelState left, right;

        public void Clear()
        {
            model = null;
            left = right = null;
            Trail.Clear();
        }

        public void Observe(VehicleBody truck, DockEnvelope.Footprint dock, bool last = false)
        {
            var ws = WorldStreamer.Active;
            if (!ws || !truck || !truck.Coupled || !truck.Trailer || !truck.Trailer.Initialized)
            {
                Clear();
                return;
            }

            var trailer = truck.Trailer;
            // A respawn (including retry or yard driver) rebuilds the model, even for a very small jump.
            if (model != trailer.Model)
            {
                Clear();
                model = trailer.Model;
                foreach (var wheel in model.Wheels)
                {
                    if (wheel.Side < 0 && (left == null || wheel.Axle.positionZ < left.Axle.positionZ)) left = wheel;
                    if (wheel.Side > 0 && (right == null || wheel.Axle.positionZ < right.Axle.positionZ)) right = wheel;
                }
            }
            if (left == null || right == null || !left.Contact || !right.Contact) return;
            var a = left.ContactPoint;
            var b = right.ContactPoint;
            // Outside the yard this point cannot belong to the final 50 m.
            double dx = ws.AnchorX + a.x - dock.X, dz = ws.AnchorY + a.z - dock.Z;
            double radius = DockTrail.RangeM + dock.Length + dock.Width;
            if (dx * dx + dz * dz > radius * radius)
            {
                Trail.Clear();
                return;
            }

            var wheels = new DockTrail.Axle(Map(a, ws), Map(b, ws));
            if (!last && !Trail.NeedsSample(wheels)) return;
            var across = new Vector3((float)(b.x - a.x), 0, (float)(b.z - a.z)).normalized;
            Trail.Record(wheels, Gap(a, -across, truck, trailer), Gap(b, across, truck, trailer), last);
        }

        static DockTrail.Point Map(Vec3 p, WorldStreamer ws) =>
            new DockTrail.Point(ws.AnchorX + p.x, ws.AnchorZ + p.y, ws.AnchorY + p.z);

        // Clearance to a side obstacle at wheel height, measured from the track centre, not the trailer skin.
        double Gap(Vec3 p, Vector3 side, VehicleBody truck, TrailerBody trailer)
        {
            var origin = new Vector3((float)p.x, (float)p.y + 0.5f, (float)p.z);
            int count = UnityEngine.Physics.RaycastNonAlloc(origin, side, hits, 4f,
                UnityEngine.Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            double best = double.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var t = hit.collider.transform;
                if (hit.distance >= best || t.IsChildOf(truck.transform) || t.IsChildOf(trailer.transform)) continue;
                best = hit.distance;
            }
            return best;
        }
    }
}
