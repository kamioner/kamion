using System;
using System.Collections.Generic;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    public static class StraightExit
    {
        /// <summary>For a straightened rig, check its full width from the front edge to
        /// a perpendicular gate line at the given distance from that edge. Contact blocks.
        /// Dock fit and gate posts are separate (include posts among obstacles).</summary>
        public static bool IsClear(Footprint rig, double frontToGateM, IReadOnlyList<Footprint> obstacles)
        {
            if (!Valid(rig) || !(frontToGateM > 0) || double.IsInfinity(frontToGateM) || obstacles == null)
                return false;

            double offset = rig.Length / 2 + frontToGateM / 2;
            var lane = new Footprint(rig.X + offset * Math.Sin(rig.Yaw),
                rig.Z + offset * Math.Cos(rig.Yaw), rig.Yaw, rig.Width, frontToGateM);
            if (!Valid(lane)) return false;

            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (!Valid(obstacle) || !(SeparatedOnAxes(lane, obstacle) || SeparatedOnAxes(obstacle, lane)))
                    return false;
            }
            return true;
        }

        // Separating axis test: project b onto the two local axes of a.
        static bool SeparatedOnAxes(Footprint a, Footprint b)
        {
            double dx = b.X - a.X, dz = b.Z - a.Z;
            double c = Math.Cos(a.Yaw), s = Math.Sin(a.Yaw);
            double cos = Math.Abs(Math.Cos(b.Yaw - a.Yaw));
            double sin = Math.Abs(Math.Sin(b.Yaw - a.Yaw));
            const double epsilonM = 1e-9; // WORKING_VALUE: roundoff at rotated contacts.
            return Math.Abs(c * dx - s * dz) > (a.Width + b.Width * cos + b.Length * sin) / 2 + epsilonM
                || Math.Abs(s * dx + c * dz) > (a.Length + b.Width * sin + b.Length * cos) / 2 + epsilonM;
        }

        static bool Valid(Footprint f) =>
            f.Width > 0 && f.Length > 0 && !double.IsInfinity(f.Width + f.Length)
            && double.IsFinite(f.X) && double.IsFinite(f.Z) && double.IsFinite(f.Yaw);
    }
}
