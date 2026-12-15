namespace Game.Vehicle.Physics
{
    /// <summary>Resultant of the foot reactions already applied by TrailerModel.LegContact.</summary>
    public readonly struct LandingLegContact
    {
        public readonly double NormalLoad;
        public readonly Vec3 Force;
        public readonly Vec3 Torque;

        LandingLegContact(double load, Vec3 force, Vec3 torque)
        {
            NormalLoad = load;
            Force = force;
            Torque = torque;
        }

        internal static LandingLegContact Read(TrailerModel trailer, in ChassisState state)
        {
            if (trailer.LandingGearLoad <= 0) return default;

            // TrailerModel.Step appends one entry per contacting wheel, then feet, then optional drag.
            int first = 0;
            foreach (var wheel in trailer.Wheels)
                if (wheel.Contact) first++;
            int end = trailer.ForceCount;
            if (trailer.AeroEnabled && state.LinearVelocity.Magnitude > 1e-3 && trailer.Def.dragArea > 0)
                end--;

            Vec3 force = Vec3.Zero, torque = Vec3.Zero;
            for (int i = first; i < end; i++)
            {
                var applied = trailer.Forces[i];
                force += applied.Force;
                torque += Vec3.Cross(applied.Point - state.CenterOfMassWorld, applied.Force);
            }
            return new LandingLegContact(trailer.LandingGearLoad, force, torque);
        }
    }
}
