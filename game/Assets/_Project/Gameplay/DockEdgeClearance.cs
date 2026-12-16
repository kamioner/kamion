using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>Signed metres after tolerance. Negative means overhang.
    /// Left/right are local -X/+X. Front faces the yard (+Z), rear the dock (-Z).</summary>
    public readonly struct DockEdgeClearance
    {
        public readonly double Left, Right, Front, Rear;
        public readonly bool DirectionMatches, Fits;

        private DockEdgeClearance(double left, double right, double front, double rear,
            bool directionMatches, bool fits)
        {
            Left = left;
            Right = right;
            Front = front;
            Rear = rear;
            DirectionMatches = directionMatches;
            Fits = fits;
        }

        static bool Valid(Footprint f) =>
            double.IsFinite(f.X) && double.IsFinite(f.Z) && double.IsFinite(f.Yaw)
            && double.IsFinite(f.Width) && f.Width > 0
            && double.IsFinite(f.Length) && f.Length > 0;

        /// <summary>False means missing, invalid or unrepresentable data.
        /// A valid measurement can still have Fits=false.</summary>
        public static bool TryMeasure(Footprint? dock, Footprint? trailer, double? tolerance,
            out DockEdgeClearance result)
        {
            result = default;
            if (!(dock is Footprint d) || !(trailer is Footprint t) || !(tolerance is double margin)
                || !Valid(d) || !Valid(t) || margin < 0 || !double.IsFinite(d.Width + d.Length + margin))
                return false;

            double delta = Math.IEEERemainder(t.Yaw - d.Yaw, 2 * Math.PI);
            double dx = t.X - d.X, dz = t.Z - d.Z;
            double c = Math.Cos(d.Yaw), s = Math.Sin(d.Yaw);
            double x = c * dx - s * dz, z = s * dx + c * dz;
            double cos = Math.Cos(delta), sin = Math.Sin(delta);
            double limitX = d.Width / 2 + margin, limitZ = d.Length / 2 + margin;
            double left = double.PositiveInfinity, right = double.PositiveInfinity;
            double front = double.PositiveInfinity, rear = double.PositiveInfinity;

            // Keep the corner arithmetic in the same order as DockEnvelope.Fits at contact.
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                double lateral = side * t.Width / 2, longitudinal = end * t.Length / 2;
                double cornerX = x + lateral * cos + longitudinal * sin;
                double cornerZ = z - lateral * sin + longitudinal * cos;
                left = Math.Min(left, limitX + cornerX);
                right = Math.Min(right, limitX - cornerX);
                front = Math.Min(front, limitZ - cornerZ);
                rear = Math.Min(rear, limitZ + cornerZ);
            }

            if (!double.IsFinite(left) || !double.IsFinite(right)
                || !double.IsFinite(front) || !double.IsFinite(rear))
                return false;

            result = new DockEdgeClearance(left, right, front, rear,
                Math.Abs(delta) < Math.PI / 2, DockEnvelope.Fits(d, t, margin));
            return true;
        }
    }
}
