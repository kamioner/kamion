using System;
using F = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>Fixed yaw in radians from +Z towards +X. Shifts in dock metres (+Z towards yard).</summary>
    public static class DockCenterCorrection
    {
        public enum Result { MissingInput, InvalidInput, WrongDirection, NoSpace, AlreadyFits, Move, PrecisionLimit }

        public static Result Evaluate(F? dock, F? trailer, double? tolerance,
            out (double X, double Z)? shift)
        {
            shift = null;
            if (!(dock is F d && trailer is F t && tolerance is double tol))
                return Result.MissingInput;
            if (!Valid(d) || !Valid(t) || tol < 0 || !Finite(d.Width + d.Length + tol)
                || !Finite(t.Yaw - d.Yaw))
                return Result.InvalidInput;

            double delta = Math.IEEERemainder(t.Yaw - d.Yaw, 2 * Math.PI);
            if (Math.Abs(delta) >= Math.PI / 2)
                return Result.WrongDirection;
            if (DockEnvelope.Fits(d, t, tol))
            {
                shift = (0, 0);
                return Result.AlreadyFits;
            }

            // Opposite corners give symmetric centre intervals [-room, room].
            double cos = Math.Abs(Math.Cos(delta)), sin = Math.Abs(Math.Sin(delta));
            double roomX = d.Width / 2 + tol - (t.Width / 2 * cos + t.Length / 2 * sin);
            double roomZ = d.Length / 2 + tol - (t.Width / 2 * sin + t.Length / 2 * cos);
            if (roomX < 0 || roomZ < 0)
                return Result.NoSpace;

            double c = Math.Cos(d.Yaw), s = Math.Sin(d.Yaw);
            double dx = t.X - d.X, dz = t.Z - d.Z;
            double x = c * dx - s * dz, z = s * dx + c * dz;
            if (!Finite(x) || !Finite(z))
                return Result.PrecisionLimit;

            // Projection onto the rectangle minimises squared distance independently per axis.
            // If world-coordinate rounding crosses an edge, retry just inside it.
            double scale = Math.Max(Math.Max(Math.Abs(d.X), Math.Abs(d.Z)),
                Math.Max(Math.Max(Math.Abs(x), Math.Abs(z)), d.Width + d.Length + tol));
            const double DoubleSpacingAtOne = 2.2204460492503131e-16;
            for (int attempt = 0; attempt <= 4; attempt++)
            {
                double inset = attempt * DoubleSpacingAtOne * scale;
                double mx = Project(x, Math.Max(0, roomX - inset)) - x;
                double mz = Project(z, Math.Max(0, roomZ - inset)) - z;
                var moved = new F(t.X + (c * mx + s * mz), t.Z + (c * mz - s * mx),
                    t.Yaw, t.Width, t.Length);
                if (DockEnvelope.Fits(d, moved, tol))
                {
                    shift = (mx, mz);
                    return Result.Move;
                }
            }
            return Result.PrecisionLimit;
        }

        static double Project(double value, double radius) => Math.Max(-radius, Math.Min(radius, value));

        static bool Valid(F f) => Finite(f.X) && Finite(f.Z) && Finite(f.Yaw)
            && Finite(f.Width) && Finite(f.Length) && f.Width > 0 && f.Length > 0;

        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
