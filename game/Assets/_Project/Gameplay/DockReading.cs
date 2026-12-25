using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>
    /// The three numbers a driver needs at the dock: how far to go, how far off the centre line, at what angle.
    /// The place is the same rectangle the unloading gate checks, so "0 m" and the green outline never promise more than the gate.
    /// </summary>
    public readonly struct DockReading
    {
        public enum State { None, WrongWay, Approach, InPlace, TooDeep }

        // WORKING_VALUE: a clean manoeuvre for the result line. It has no effect on the payment.
        public const double PerfectOffsetM = 0.30, PerfectAngleDeg = 3;

        /// <summary>Metres left until the whole trailer is between the lines (0 = inside or too deep).</summary>
        public readonly double ToGoM;
        /// <summary>Trailer rear off the centre line in metres. Positive = towards the dock's +X.</summary>
        public readonly double RearOffsetM;
        /// <summary>Trailer against the place in degrees, 0 = straight. Positive = turned from +Z towards +X.</summary>
        public readonly double AngleDeg;
        public readonly State Now;

        DockReading(double toGo, double offset, double angle, State now)
        {
            ToGoM = toGo;
            RearOffsetM = offset;
            AngleDeg = angle;
            Now = now;
        }

        public bool Perfect => Now == State.InPlace && Math.Abs(RearOffsetM) <= PerfectOffsetM && Math.Abs(AngleDeg) <= PerfectAngleDeg;

        public static DockReading Measure(Footprint dock, Footprint trailer)
        {
            if (!DockEdgeClearance.TryMeasure(dock, trailer, 0d, out var edge)) return default;
            double delta = Math.IEEERemainder(trailer.Yaw - dock.Yaw, 2 * Math.PI);
            double dx = trailer.X - dock.X, dz = trailer.Z - dock.Z;
            double x = Math.Cos(dock.Yaw) * dx - Math.Sin(dock.Yaw) * dz;
            double rear = x - trailer.Length / 2 * Math.Sin(delta);
            var now = !edge.DirectionMatches ? State.WrongWay
                : edge.Fits ? State.InPlace
                : edge.Rear < 0 ? State.TooDeep : State.Approach;
            return new DockReading(Math.Max(0, -edge.Front), rear, delta * 180 / Math.PI, now);
        }
    }
}
