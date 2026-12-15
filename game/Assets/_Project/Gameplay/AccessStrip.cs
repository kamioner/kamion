using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    public static class AccessStrip
    {
        /// <summary>Use the same total rig dimensions and margin as TruckBayFit.
        /// The proposed poses are in a common XZ frame. Contact blocks the driveway.</summary>
        public static bool CanPark(double bayLength, double bayWidth, double rigLength,
            double rigWidth, double margin, Footprint strip, Footprint tractor, Footprint? trailer = null)
        {
            return TruckBayFit.Fits(bayLength, bayWidth, rigLength, rigWidth, margin)
                && Valid(strip) && Clear(strip, tractor)
                && (!trailer.HasValue || Clear(strip, trailer.Value));
        }

        static bool Valid(Footprint f) =>
            f.Width > 0 && f.Length > 0 && double.IsFinite(f.Width + f.Length)
            && double.IsFinite(f.X) && double.IsFinite(f.Z) && double.IsFinite(f.Yaw);

        static bool Clear(Footprint strip, Footprint body) =>
            Valid(body) && (Separated(strip, body) || Separated(body, strip));

        // Project onto both axes of a. Swapping the arguments covers the other two axes.
        static bool Separated(Footprint a, Footprint b)
        {
            const double epsilonM = 1e-9; // WORKING_VALUE: rotated contact, as in StraightExit.
            double dx = b.X - a.X, dz = b.Z - a.Z;
            double c = Math.Cos(a.Yaw), s = Math.Sin(a.Yaw);
            double cos = Math.Abs(Math.Cos(b.Yaw - a.Yaw));
            double sin = Math.Abs(Math.Sin(b.Yaw - a.Yaw));
            return Math.Abs(c * dx - s * dz) > (a.Width + b.Width * cos + b.Length * sin) / 2 + epsilonM
                || Math.Abs(s * dx + c * dz) > (a.Length + b.Width * sin + b.Length * cos) / 2 + epsilonM;
        }
    }
}
