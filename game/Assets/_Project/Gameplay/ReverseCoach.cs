using System;
using F = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>Steering advice only. All positions below are in the frame of the unloading rectangle.</summary>
    public sealed class ReverseCoach
    {
        public enum Cue { None, Left, Right, Straight, Straighten, Entering, Unfold, PullAhead, Resume, Stop, Check }

        const double Deg = Math.PI / 180;
        readonly ReversePath turn = new ReversePath(4.5, 0.1);
        readonly ReversePath preview = new ReversePath(12, 0.1);
        Cue current;
        double held, regain, stalled;
        bool rolling;

        public bool Pulling => current == Cue.Unfold || current == Cue.PullAhead || current == Cue.Resume;

        public void Reset()
        {
            current = Cue.None;
            held = regain = stalled = 0;
            rolling = false;
        }

        // WORKING_VALUE: don't chatter around the steering threshold. A stop, fold or loss of
        // the reference takes priority over the minimum reading time.
        public Cue Tick(in ReversePath.Rig rig, double centreAhead, in F dock, in F box,
            double bend, double wheel, double speed, bool reverse, double dt, bool accelerating = false)
        {
            var next = Decide(rig, centreAhead, dock, box, bend, wheel, speed, reverse);
            // A wheel caught on a kerb can rock back and forth while every projected
            // pose still looks clear. Ignore take-off, braking and deliberate stops.
            if (!reverse) rolling = false;
            else if (speed < -0.4) rolling = true;
            stalled = rolling && accelerating && speed > -0.25 && Steering(next) ? stalled + dt : 0;
            if (Steering(next) && (stalled >= 1.5 || current == Cue.Check && speed > -0.25))
                next = Cue.Check;
            // Drop untrustworthy guidance immediately, but don't flash a turn on
            // every crossing of the speed or lateral limit.
            if (next == Cue.None) regain = 0.3;
            else if (Steering(next) && regain > 0)
            {
                regain -= dt;
                if (regain > 0) return Cue.None;
            }
            else regain = 0;
            held += dt;
            if (next != current)
            {
                if (Steering(current) && Steering(next) && held < 0.65) return current;
                held = 0;
                current = next;
            }
            return current;
        }

        static bool Steering(Cue cue) => cue >= Cue.Left && cue <= Cue.Entering;

        Cue Decide(in ReversePath.Rig rig, double centreAhead, in F dock, in F box,
            double bend, double wheel, double speed, bool reverse)
        {
            if (!DockEdgeClearance.TryMeasure(dock, box, 0, out var edge) || !edge.DirectionMatches ||
                !(rig.Axle > 0 && rig.Wheelbase > 0 && Math.Abs(centreAhead) < box.Length / 2 &&
                  Math.Abs(wheel) <= 45 * Deg && Math.Abs(bend) <= ReversePath.MaxBend && Math.Abs(speed) <= 2.5) ||
                dock.Width <= box.Width || dock.Length <= box.Length) return Cue.None;
            if (edge.Fits) return Cue.Stop;

            double yaw = Math.IEEERemainder(box.Yaw - dock.Yaw, 2 * Math.PI);
            double c = Math.Cos(dock.Yaw), s = Math.Sin(dock.Yaw);
            double dx = box.X - dock.X, dz = box.Z - dock.Z;
            double x = dx * c - dz * s, z = dx * s + dz * c;
            if (Math.Abs(x) > 45 || z > 65 || z < -4 || (z < 12 && Math.Abs(x) > 6)) return Cue.None;
            if (!reverse && !Pulling) return Cue.None;
            if (Math.Abs(bend) >= (current == Cue.Unfold ? 28 : 54) * Deg) return Cue.Unfold;
            if (edge.Rear < 0 || (current == Cue.PullAhead && z < 11)) return Cue.PullAhead;
            Cue backing = Backing(rig, centreAhead, dock, box, edge, bend, wheel, speed, x, z, yaw);
            // After a pull-up, only ask for R if there is a known way back.
            return !reverse && Steering(backing) ? Cue.Resume : backing;
        }

        Cue Backing(in ReversePath.Rig rig, double centreAhead, in F dock, in F box, in DockEdgeClearance edge,
            double bend, double wheel, double speed, double x, double z, double yaw)
        {
            // Can the driver simply let the wheel return? Check the whole box, not just its tail.
            if (z < 13)
            {
                preview.Solve(rig, 0, bend);
                // Allow room for the driver to react before the corners reach either line.
                var inset = new F(dock.X, dock.Z, dock.Yaw, dock.Width - 0.24, dock.Length - 0.6);
                int fit = preview.FirstFit(inset, box, centreAhead);
                if (fit >= 0)
                {
                    if (Math.Abs(wheel) > 4 * Deg) return Cue.Straighten;
                    return edge.Rear < box.Length && edge.Left >= 0 && edge.Right >= 0 && Math.Abs(yaw) < 5 * Deg
                        ? Cue.Entering : Cue.Straight;
                }
                if (z < 1.5) return Cue.PullAhead;
            }

            // Preview the bogie after reaction and wheel return. Positive wheel turns the
            // tractor right, decreasing articulation in reverse. Average the steering curvature.
            double horizon = Math.Max(0.9, Math.Abs(speed) * (0.35 + Math.Abs(wheel) / (30 * Deg)));
            turn.Solve(rig, Math.Atan(0.65 * Math.Tan(wheel)), bend);
            int i = Math.Min(turn.Count - 1, (int)Math.Round(horizon / turn.StepM));
            var pose = turn[i];
            var axle = pose.Point(0, -rig.Axle);
            double ahead = axle.Z - centreAhead;
            double ax = x + axle.X * Math.Cos(yaw) + ahead * Math.Sin(yaw);
            double az = z - axle.X * Math.Sin(yaw) + ahead * Math.Cos(yaw) + rig.Axle + centreAhead;

            double heading = yaw + pose.Yaw;
            double error = ax, target = 0;
            bool curved = Wiadukt(dock) && az > 6;
            if (curved)
            {
                if (!Reference(ax, az, ref heading, out error, out target)) return Cue.None;
            }
            else if (Math.Abs(ax) > 5 || az > 26) return Cue.None;
            if (Math.Abs(heading) > 38 * Deg) return Cue.None;

            // First point the reversing trailer towards the track, then match the tangent.
            // A positive lateral error requires a positive yaw, hence a smaller bend.
            double desired = target + 2.3 * (heading - Math.Atan(error / 8));
            // At the Wiadukt gate chasing the lateral error immediately swings the cab
            // into the fence. Ease into the measured bend before correcting across it.
            if (curved && az > 47) desired = Math.Max(desired, -28 * Deg);
            double limit = (curved ? 43 : 32) * Deg;
            double residual = pose.Bend - Math.Clamp(desired, -limit, limit);
            if (residual > (current == Cue.Right ? 1 : 7) * Deg) return Cue.Right;
            if (residual < -(current == Cue.Left ? 1 : 7) * Deg) return Cue.Left;
            // Both mean centred wheels. Avoid inserting a third line between successive turns.
            return Math.Abs(wheel) > 4 * Deg || (current == Cue.Straighten && held < 3)
                ? Cue.Straighten : Cue.Straight;
        }

        // Also covers the shortened course. Never apply the winding approach at another yard.
        static bool Wiadukt(in F d) => Math.Abs(d.X - 776199.73) < 0.1 && Math.Abs(d.Z - 589670.93) < 0.1 &&
            Math.Abs(d.Yaw + 2.3916) < 0.001;

        static bool Reference(double x, double z, ref double heading, out double error, out double target)
        {
            double best = double.PositiveInfinity, yaw = 0;
            error = target = 0;
            for (int i = 1; i < approach.Length; i++)
            {
                var a = approach[i - 1];
                var b = approach[i];
                double dx = b.X - a.X, dz = b.Z - a.Z;
                double t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz), 0, 1);
                double ex = x - a.X - t * dx, ez = z - a.Z - t * dz;
                double distance = ex * ex + ez * ez;
                if (distance >= best) continue;
                best = distance;
                yaw = a.Yaw + t * (b.Yaw - a.Yaw);
                target = a.Bend + t * (b.Bend - a.Bend);
                error = ex * Math.Cos(yaw) - ez * Math.Sin(yaw);
            }
            heading -= yaw;
            return best < 25;
        }

        readonly struct Mark
        {
            public readonly double X, Z, Yaw, Bend;
            public Mark(double x, double z, double yaw, double bend)
            {
                X = x; Z = z; Yaw = yaw * Deg; Bend = bend * Deg;
            }
        }

        // Own measured reverse through the gate around the building, sampled every 2 m
        // (codex-latwe-rampy-s25/etap2-powrot/actual0.csv). Middle axle relative to the
        // parked middle axle, trailer heading relative to the dock, cab minus trailer.
        static readonly Mark[] approach =
        {
            new Mark(-36.50, 52.56, -65.16, -4.99),
            new Mark(-34.69, 51.70, -63.70, -8.07),
            new Mark(-32.86, 50.76, -61.30, -12.49),
            new Mark(-31.12, 49.75, -57.56, -16.38),
            new Mark(-29.48, 48.63, -52.95, -18.59),
            new Mark(-27.97, 47.39, -47.72, -21.47),
            new Mark(-26.55, 45.98, -41.52, -22.83),
            new Mark(-25.26, 44.39, -34.76, -24.96),
            new Mark(-24.18, 42.72, -27.60, -25.82),
            new Mark(-23.32, 40.93, -20.19, -26.32),
            new Mark(-22.72, 39.07, -12.55, -22.53),
            new Mark(-22.36, 37.05, -7.05, -5.88),
            new Mark(-22.13, 35.05, -6.10, 11.00),
            new Mark(-21.87, 33.11, -9.97, 20.56),
            new Mark(-21.44, 31.20, -16.13, 30.42),
            new Mark(-20.72, 29.29, -27.41, 40.95),
            new Mark(-19.63, 27.61, -41.10, 41.97),
            new Mark(-18.21, 26.26, -55.42, 37.73),
            new Mark(-16.47, 25.27, -66.90, 29.31),
            new Mark(-14.52, 24.60, -75.38, 19.09),
            new Mark(-12.63, 24.19, -80.16, 7.08),
            new Mark(-10.65, 23.88, -81.47, -5.85),
            new Mark(-8.65, 23.57, -79.66, -14.43),
            new Mark(-6.67, 23.16, -75.06, -28.13),
            new Mark(-4.82, 22.55, -65.89, -34.31),
            new Mark(-3.07, 21.61, -54.73, -41.00),
            new Mark(-1.55, 20.28, -40.12, -39.98),
            new Mark(-0.42, 18.65, -26.85, -37.83),
            new Mark(0.33, 16.78, -15.07, -30.23),
            new Mark(0.72, 14.85, -6.53, -21.81),
            new Mark(0.86, 12.82, -0.50, -15.35),
            new Mark(0.81, 10.83, 3.48, -7.26),
            new Mark(0.66, 8.83, 4.96, 0.20),
            new Mark(0.49, 6.81, 4.93, 2.01),
            new Mark(0.32, 4.79, 4.25, 6.80),
            new Mark(0.21, 2.88, 2.33, 6.06),
            new Mark(0.15, 0.83, 0.72, 7.01),
        };
    }
}
