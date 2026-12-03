using System;
using Game.Vehicle.Physics;

namespace PhysicsRunner.Sim
{
    /// <summary>Axis-aligned collider box in the body (vehicle) frame [m].</summary>
    public struct ColliderBox
    {
        public string Name;
        public Vec3 Center, Size;
        public ColliderBox(string name, Vec3 center, Vec3 size) { Name = name; Center = center; Size = size; }
    }

    /// <summary>Runner geometry fallback and velocity prediction for the shared ADR 0165 contact solver.</summary>
    public sealed class BodyGroundContact : CompliantBodyContact
    {
        public static double DefaultHertz = DefaultFrequency, DefaultDampingRatio = DefaultDamping;

        public BodyGroundContact(ColliderBox[] boxes) : base(Array.ConvertAll(boxes,
            b => new BodyBoxDefinition { name = b.Name, center = b.Center, size = b.Size }))
        {
            Hertz = DefaultHertz;
            DampingRatio = DefaultDampingRatio;
        }

        public void Solve(RigidBody6Dof b, Vec3 force, Vec3 torque, double dt, IGroundQuery ground)
        {
            if (FindContacts(b.State, b.Mass, b.InvInertiaLocal, dt, ground))
                Solve(dt, b.Velocity + (force / b.Mass + b.Gravity) * dt, b.PredictAngularVelocity(torque, dt));
        }
        // ---------------- collider sets (mirror of the Unity graybox builders) ----------------

        /// <summary>
        /// Tractor chassis-ground colliders: the definition's <c>bodyBoxes</c> with <c>ground = true</c> (ADR 0228: one geometry
        /// source, the same boxes feed the tractor-trailer contact). A definition without body boxes falls back to
        /// <see cref="DerivedTractorColliders"/>.
        /// </summary>
        public static ColliderBox[] TractorColliders(VehicleDefinition def) =>
            def.bodyBoxes != null && def.bodyBoxes.Length > 0 ? FromBoxes(def.bodyBoxes) : DerivedTractorColliders(def);

        /// <summary>Trailer chassis-ground colliders from the definition's ground-flagged <c>bodyBoxes</c> (fallback <see cref="DerivedTrailerColliders"/>).</summary>
        public static ColliderBox[] TrailerColliders(TrailerDefinition def) =>
            def.bodyBoxes != null && def.bodyBoxes.Length > 0 ? FromBoxes(def.bodyBoxes) : DerivedTrailerColliders(def);

        static ColliderBox[] FromBoxes(BodyBoxDefinition[] boxes)
        {
            int n = 0;
            foreach (var b in boxes) if (b.ground) n++;
            var r = new ColliderBox[n];
            int k = 0;
            foreach (var b in boxes) if (b.ground) r[k++] = new ColliderBox(b.name, b.center, b.size);
            return r;
        }

        /// <summary>
        /// Tractor colliders as built by GrayboxTractorBuilder.Build (game/Assets/_Project/Vehicle/Runtime, "colliders"
        /// block) with TractorDimensions defaults; the wheelbase is taken from the definition (front axle positionZ).
        /// Values are DERIVED from those files (ADR 0158). Since ADR 0228 only the fallback and the test oracle for the
        /// definition's body boxes.
        /// </summary>
        public static ColliderBox[] DerivedTractorColliders(VehicleDefinition def)
        {
            double wheelbase = 0;
            foreach (var a in def.axles) wheelbase = Math.Max(wheelbase, a.positionZ);
            const double frontOverhang = 1.45, rearOverhang = 0.80, cabWidth = 2.49, overallHeight = 3.75;
            const double cabBackBehindFrontAxle = 0.95, cabBodyBottom = 1.15, frameWidthOuter = 0.85, frameTopHeight = 0.97;
            double frontFace = wheelbase + frontOverhang, rearEnd = -rearOverhang, cabRear = wheelbase - cabBackBehindFrontAxle;
            double frameLen = frontFace - rearEnd;
            double cabLen = frontFace - 0.05 - cabRear, cabH = overallHeight - cabBodyBottom;
            return new[]
            {
                new ColliderBox("Frame", new Vec3(0, frameTopHeight - 0.11, rearEnd + frameLen * 0.5), new Vec3(frameWidthOuter, 0.22, frameLen)),
                new ColliderBox("Cab", new Vec3(0, cabBodyBottom + cabH * 0.5, cabRear + cabLen * 0.5), new Vec3(cabWidth, cabH, cabLen)),
                new ColliderBox("Bumper", new Vec3(0, 0.60, frontFace - 0.10), new Vec3(cabWidth - 0.04, 0.50, 0.20)),
            };
        }

        /// <summary>
        /// Trailer colliders as built by GrayboxTrailerBuilder.Build with TrailerDimensions defaults (13.6 x 2.55 x 4.0 m)
        /// and the definition's cargo bay / landing gear positions. DERIVED — keep in sync (ADR 0158).
        /// </summary>
        public static ColliderBox[] DerivedTrailerColliders(TrailerDefinition def)
        {
            const double length = 13.6, width = 2.55, height = 4.0, frontWall = 0.05, plateBottom = 1.15, beamBottom = 0.92;
            const double rupdBottom = 0.40, rupdTop = 0.55;
            double front = def.cargoBay.frontZ + frontWall, rear = front - length;
            double floorBottom = def.cargoBay.floorHeight - 0.10;
            double lgZ = def.landingGear.positionZ;
            return new[]
            {
                new ColliderBox("Body", new Vec3(0, (plateBottom + 0.07 + height) * 0.5, (front + rear) * 0.5),
                    new Vec3(width, height - plateBottom - 0.07, length)),
                new ColliderBox("Beams", new Vec3(0, (beamBottom + floorBottom) * 0.5, (lgZ - 0.4 + rear + 0.1) * 0.5),
                    new Vec3(1.2, floorBottom - beamBottom, lgZ - 0.4 - rear - 0.1)),
                new ColliderBox("RearUnderrun", new Vec3(0, (rupdBottom + rupdTop) * 0.5, rear + 0.25),
                    new Vec3(2.35, rupdTop - rupdBottom, 0.12)),
            };
        }
    }
}
