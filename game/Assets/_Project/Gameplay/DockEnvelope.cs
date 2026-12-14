using System;

namespace Game.Gameplay
{
    /// <summary>Horizontal footprint in metres. Centres are geometric centres, not the kingpin.
    /// Yaw is in radians from +Z towards +X. Dock +Z points out towards the yard.</summary>
    public static class DockEnvelope
    {
        public readonly struct Footprint
        {
            public readonly double X, Z, Yaw, Width, Length;

            public Footprint(double x, double z, double yaw, double width, double length)
            {
                X = x;
                Z = z;
                Yaw = yaw;
                Width = width;
                Length = length;
            }
        }

        /// <summary>Trailer rear must face into the dock. Tolerance expands each edge in metres.</summary>
        public static bool Fits(Footprint dock, Footprint trailer, double tolerance)
        {
            if (!(dock.Width > 0 && dock.Length > 0 && trailer.Width > 0 && trailer.Length > 0
                && tolerance >= 0) || double.IsInfinity(dock.Width + dock.Length + tolerance))
                return false;

            double delta = Math.IEEERemainder(trailer.Yaw - dock.Yaw, 2 * Math.PI);
            if (!(Math.Abs(delta) < Math.PI / 2))
                return false;

            double dx = trailer.X - dock.X, dz = trailer.Z - dock.Z;
            double c = Math.Cos(dock.Yaw), s = Math.Sin(dock.Yaw);
            double x = c * dx - s * dz, z = s * dx + c * dz;
            double cos = Math.Cos(delta), sin = Math.Sin(delta);
            double limitX = dock.Width / 2 + tolerance, limitZ = dock.Length / 2 + tolerance;

            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                double lateral = side * trailer.Width / 2;
                double longitudinal = end * trailer.Length / 2;
                double cornerX = x + lateral * cos + longitudinal * sin;
                double cornerZ = z - lateral * sin + longitudinal * cos;
                if (!(Math.Abs(cornerX) <= limitX && Math.Abs(cornerZ) <= limitZ))
                    return false;
            }
            return true;
        }
    }
}
