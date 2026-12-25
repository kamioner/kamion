using System;

namespace Game.Gameplay
{
    /// <summary>
    /// Where the trailer goes if the driver keeps the wheel as it is now. Low-speed kinematics (no slip): the tractor turns
    /// about its rear axle, the trailer follows its kingpin. Same model as the swept-path check of the courses.
    /// Frame: the trailer at the first point. Origin at the kingpin, +Z along the trailer, +X to its right, yaw in radians
    /// from +Z towards +X. Pure, all buffers are allocated once.
    /// </summary>
    public sealed class ReversePath
    {
        /// <summary>Metres. <see cref="Jaw"/> = fifth wheel ahead of the tractor rear axle, <see cref="Axle"/> = kingpin to the
        /// middle trailer axle.</summary>
        public readonly struct Rig
        {
            public readonly double Wheelbase, Jaw, Axle;
            public Rig(double wheelbase, double jaw, double axle)
            {
                if (!(wheelbase > 0) || !(axle > 0) || double.IsNaN(jaw) || double.IsInfinity(wheelbase + jaw + axle))
                    throw new ArgumentOutOfRangeException(nameof(wheelbase));
                Wheelbase = wheelbase;
                Jaw = jaw;
                Axle = axle;
            }
        }

        public readonly struct Pose
        {
            /// <summary>Kingpin and trailer yaw.</summary>
            public readonly double X, Z, Yaw;
            /// <summary>Tractor yaw minus trailer yaw.</summary>
            public readonly double Bend;
            public Pose(double x, double z, double yaw, double bend) { X = x; Z = z; Yaw = yaw; Bend = bend; }

            /// <summary>A point fixed to the trailer (right, ahead of the kingpin).</summary>
            public (double X, double Z) Point(double right, double ahead)
            {
                double c = Math.Cos(Yaw), s = Math.Sin(Yaw);
                return (X + right * c + ahead * s, Z - right * s + ahead * c);
            }
        }

        // WORKING_VALUE: beyond this bend the cab is about to touch the trailer, a longer line would only mislead.
        public const double MaxBend = 75 * Math.PI / 180;

        readonly Pose[] poses;
        readonly double step;

        public ReversePath(double lengthM, double stepM)
        {
            if (!(stepM > 0) || !(lengthM >= stepM) || double.IsInfinity(lengthM)) throw new ArgumentOutOfRangeException(nameof(stepM));
            step = stepM;
            poses = new Pose[(int)Math.Round(lengthM / stepM) + 1];
        }

        public double StepM => step;
        public int Capacity => poses.Length;
        /// <summary>Points computed. Fewer than <see cref="Capacity"/> when the combination would fold.</summary>
        public int Count { get; private set; }
        public Pose this[int index] => index >= 0 && index < Count ? poses[index] : throw new ArgumentOutOfRangeException(nameof(index));

        /// <param name="steer">Road-wheel angle in radians, positive = right.</param>
        /// <param name="bend">Tractor yaw minus trailer yaw in radians.</param>
        /// <param name="direction">-1 backwards, +1 forwards. One step is <see cref="StepM"/> of the tractor rear axle.</param>
        public void Solve(in Rig rig, double steer, double bend, int direction = -1)
        {
            Count = 0;
            if (double.IsNaN(steer + bend) || double.IsInfinity(steer + bend) || Math.Abs(steer) >= Math.PI / 2) return;
            double ds = direction < 0 ? -step : step;
            double turn = Math.Tan(steer) / rig.Wheelbase;   // tractor yaw per metre
            double x = 0, z = 0, yaw = 0, cab = bend;
            for (int i = 0; ; i++)
            {
                double fold = cab - yaw;
                if (i > 0 && Math.Abs(fold) > MaxBend && Math.Abs(fold) > Math.Abs(poses[i - 1].Bend)) return;
                poses[i] = new Pose(x, z, yaw, fold);
                Count = i + 1;
                if (Count == poses.Length) return;

                // Midpoint rule. The tractor yaw is exact, it changes linearly with the distance.
                double cabMid = cab + turn * ds / 2;
                double yawMid = yaw + TrailerTurn(rig, turn, fold) * ds / 2;
                double yawNext = yaw + TrailerTurn(rig, turn, cabMid - yawMid) * ds;
                double c = Math.Cos(cabMid), s = Math.Sin(cabMid);
                x += (s + rig.Jaw * turn * c) * ds;
                z += (c - rig.Jaw * turn * s) * ds;
                yaw = yawNext;
                cab += turn * ds;
            }
        }

        /// <summary>First point at which the whole trailer is inside the place, -1 = this wheel angle misses it.</summary>
        /// <param name="trailer">The trailer now, i.e. at the first point.</param>
        /// <param name="centreAhead">Centre of that rectangle ahead of the kingpin (negative).</param>
        public int FirstFit(in DockEnvelope.Footprint dock, in DockEnvelope.Footprint trailer, double centreAhead)
        {
            double c = Math.Cos(trailer.Yaw), s = Math.Sin(trailer.Yaw);
            double pinX = trailer.X - centreAhead * s, pinZ = trailer.Z - centreAhead * c;
            for (int i = 0; i < Count; i++)
            {
                var (x, z) = poses[i].Point(0, centreAhead);
                if (DockEnvelope.Fits(dock, new DockEnvelope.Footprint(pinX + x * c + z * s, pinZ - x * s + z * c,
                        trailer.Yaw + poses[i].Yaw, trailer.Width, trailer.Length), 0)) return i;
            }
            return -1;
        }

        static double TrailerTurn(in Rig rig, double turn, double bend) =>
            (Math.Sin(bend) + rig.Jaw * turn * Math.Cos(bend)) / rig.Axle;
    }
}
