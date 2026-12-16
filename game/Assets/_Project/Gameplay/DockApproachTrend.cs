using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>One dock, two trailer poses. Yaw in radians from +Z towards +X.</summary>
    public static class DockApproachTrend
    {
        public enum Change { Unchanged, Improved, Worsened }

        public readonly struct Reading
        {
            public readonly double DistanceMetres, AbsoluteYawErrorRadians;
            public readonly bool Fits;

            internal Reading(Footprint dock, Footprint pose, double tolerance, string parameter)
            {
                double x = Math.Abs(pose.X - dock.X);
                double z = Math.Abs(pose.Z - dock.Z);
                double scale = Math.Max(x, z);
                double ratio = scale == 0 ? 0 : Math.Min(x, z) / scale;
                DistanceMetres = scale * Math.Sqrt(1 + ratio * ratio);
                AbsoluteYawErrorRadians = Math.Abs(Math.IEEERemainder(pose.Yaw - dock.Yaw, 2 * Math.PI));
                if (!Finite(DistanceMetres) || !Finite(AbsoluteYawErrorRadians))
                    throw new ArgumentOutOfRangeException(parameter);

                Fits = DockEnvelope.Fits(dock, pose, tolerance);
            }
        }

        public readonly struct Result
        {
            public readonly Reading Before, After;
            public Change DistanceChange => Direction(Before.DistanceMetres, After.DistanceMetres);
            public Change AngleChange => Direction(Before.AbsoluteYawErrorRadians, After.AbsoluteYawErrorRadians);

            internal Result(Reading before, Reading after)
            {
                Before = before;
                After = after;
            }

            private static Change Direction(double before, double after) =>
                after < before ? Change.Improved : after > before ? Change.Worsened : Change.Unchanged;
        }

        /// <summary>Tolerance expands each edge in metres. Missing inputs throw ArgumentNullException,
        /// invalid geometry or unrepresentable measurements throw ArgumentOutOfRangeException.</summary>
        public static Result Compare(Footprint? dock, Footprint? before, Footprint? after, double? tolerance)
        {
            Footprint target = Require(dock, nameof(dock));
            double margin = tolerance ?? throw new ArgumentNullException(nameof(tolerance));
            if (margin < 0 || !Finite(target.Width + target.Length + margin))
                throw new ArgumentOutOfRangeException(nameof(tolerance));

            return new Result(
                new Reading(target, Require(before, nameof(before)), margin, nameof(before)),
                new Reading(target, Require(after, nameof(after)), margin, nameof(after)));
        }

        private static Footprint Require(Footprint? input, string parameter)
        {
            Footprint f = input ?? throw new ArgumentNullException(parameter);
            if (!Finite(f.X) || !Finite(f.Z) || !Finite(f.Yaw) ||
                !Finite(f.Width) || !Finite(f.Length) || f.Width <= 0 || f.Length <= 0)
                throw new ArgumentOutOfRangeException(parameter);
            return f;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
