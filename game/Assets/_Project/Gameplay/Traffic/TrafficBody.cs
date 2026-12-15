using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    // Planar rigid vehicle. The session owns the fixed clock and physics scene.
    public sealed class TrafficBody
    {
        // Continuous lane axis in XZ. Stations and obstacle rear use the same metres.
        public interface IAxis
        {
            float Project(Vector2 point);
            Vector2 Point(float station);
        }

        readonly Rigidbody body;
        readonly TrafficProfiles.Profile profile;
        readonly IAxis axis;
        readonly TrafficProfiles.Outline outline;

        public TrafficProfiles.Body Footprint => outline.Lead;
        public float Station { get; private set; }
        public float FrontStation { get; private set; }
        public float Speed => Horizontal(body.linearVelocity).magnitude;

        static Vector2 Horizontal(Vector3 v) => new Vector2(v.x, v.z);
        Vector2 Heading => Horizontal(body.rotation * Vector3.forward).normalized;
        Vector2 Pivot => Horizontal(body.position) + Heading * (profile.Length / 2 - profile.Nose);

        // Origin at geometric centre. Articulated vehicles need a separate trailer body.
        public TrafficBody(Rigidbody rigidbody, TrafficProfiles.Profile vehicle, IAxis lane)
        {
            if (!vehicle.Valid || vehicle.Type == TrafficProfiles.Kind.Truck)
                throw new ArgumentException(nameof(vehicle));
            if (!rigidbody || rigidbody.isKinematic) throw new ArgumentException(nameof(rigidbody));
            axis = lane ?? throw new ArgumentNullException(nameof(lane));
            body = rigidbody;
            profile = vehicle;
            body.mass = profile.MassKg;
            body.constraints = RigidbodyConstraints.FreezePositionY |
                RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            outline = new TrafficProfiles.Outline(profile, Pivot, Heading);
            Sample();
        }

        // Refresh after physics, before the next shared snapshot.
        public void Sample()
        {
            outline.Sample(Pivot, Heading);
            Station = axis.Project(Horizontal(body.position));
            var box = Footprint;
            FrontStation = Mathf.Max(axis.Project(box.Front + box.HalfWidth),
                                     axis.Project(box.Front - box.HalfWidth));
        }

        // Call once before simulation. requestedSpeed comes from the session;
        // obstacleRear is a stationary boundary, +infinity for open road.
        public void Apply(float dt, float requestedSpeed, float obstacleRear, float clearance)
        {
            if (!(dt > 0) || !float.IsFinite(dt) || !(clearance >= 0) ||
                float.IsNaN(obstacleRear) || !float.IsFinite(requestedSpeed))
                throw new ArgumentOutOfRangeException();

            // WORKING_VALUE: steering preview, response time, lateral limit and
            // braking reserve for discrete steps and front corner sweep.
            float speed = Speed;
            float preview = Mathf.Max(3f, speed * 0.6f);
            Vector2 chord = axis.Point(Station + preview) - Horizontal(body.position);
            Vector2 forward = Heading;
            Vector2 right = new Vector2(forward.y, -forward.x);
            float curvature = 2 * Vector2.Dot(right, chord) / Mathf.Max(chord.sqrMagnitude, 0.01f);
            const float lateralLimit = 5f;
            float target = Mathf.Clamp(requestedSpeed, 0, profile.MaxSpeed);
            if (Mathf.Abs(curvature) > 0)
                target = Mathf.Min(target, Mathf.Sqrt(lateralLimit / Mathf.Abs(curvature)));

            float remaining = Mathf.Max(0, obstacleRear - FrontStation - clearance - 0.05f);
            float brake = profile.Braking * 0.75f;
            float safeSpeed = Mathf.Sqrt(2 * brake * remaining + brake * brake * dt * dt) - brake * dt;
            target = Mathf.Min(target, Mathf.Min(Mathf.Max(0, safeSpeed), remaining * 2f));

            Vector2 velocity = Horizontal(body.linearVelocity);
            float drive = Mathf.Clamp((target - Vector2.Dot(velocity, forward)) / dt,
                -profile.Braking, profile.Acceleration);
            float yawRate = speed * curvature;
            float lateral = Mathf.Clamp(speed * yawRate - Vector2.Dot(velocity, right) / 0.08f,
                -lateralLimit, lateralLimit);
            Vector2 acceleration = forward * drive + right * lateral;
            body.AddForce(new Vector3(acceleration.x, 0, acceleration.y), ForceMode.Acceleration);
            body.AddTorque(Vector3.up * ((yawRate - body.angularVelocity.y) / 0.08f),
                ForceMode.Acceleration);
        }
    }
}
