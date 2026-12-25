using System;
using Game.Gameplay;
using Xunit;

namespace DockRunner.Tests
{
    public class ReversePathTests
    {
        // tractor_4x2_generic + curtainsider_tridem_13_6
        static readonly ReversePath.Rig Rig = new ReversePath.Rig(3.7, 0.68, 7.63);
        const double Deg = Math.PI / 180;

        [Fact]
        public void StraightRigBacksAlongAStraightLine()
        {
            var path = new ReversePath(12, 0.25);
            path.Solve(Rig, 0, 0);
            Assert.Equal(49, path.Count);
            for (int i = 0; i < path.Count; i++)
            {
                Assert.Equal(0, path[i].X, 12);
                Assert.Equal(-0.25 * i, path[i].Z, 9);
                Assert.Equal(0, path[i].Yaw, 12);
            }
        }

        // Steady turn: tractor rear axle on R, kingpin on sqrt(R² + jaw²), trailer axle on sqrt(R² + jaw² - axle²).
        [Theory]
        [InlineData(15, 1, 1)]
        [InlineData(15, -1, 1)]
        [InlineData(12.5, 1, -1)]
        [InlineData(12.5, -1, -1)]
        [InlineData(40, 1, -1)]
        public void SteadyTurnStaysOnKnownCircles(double radius, int side, int direction)
        {
            double steer = side * Math.Atan(Rig.Wheelbase / radius);
            double pin = Math.Sqrt(radius * radius + Rig.Jaw * Rig.Jaw), axle = Math.Sqrt(pin * pin - Rig.Axle * Rig.Axle);
            // Angle between tractor and trailer that keeps both on the same centre.
            double bend = side * (Math.Asin(Rig.Axle / pin) - Math.Asin(Rig.Jaw / pin));
            // The turn centre in the trailer frame: beside the trailer axle.
            double cx = side * axle, cz = -Rig.Axle;

            var path = new ReversePath(10, 0.1);
            path.Solve(Rig, steer, bend, direction);
            Assert.Equal(path.Capacity, path.Count);
            for (int i = 0; i < path.Count; i++)
            {
                var p = path[i];
                Assert.Equal(pin, Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Z - cz) * (p.Z - cz)), 2);
                var (ax, az) = p.Point(0, -Rig.Axle);
                Assert.Equal(axle, Math.Sqrt((ax - cx) * (ax - cx) + (az - cz) * (az - cz)), 2);
                Assert.Equal(bend, p.Bend, 2);
            }
            // The yaw changes by distance / radius.
            Assert.Equal(side * direction * 10 / radius, path[path.Count - 1].Yaw, 2);
        }

        // Tractrix with the jaw on the rear axle: tan(bend/2) grows by exp(s/axle) when a straight tractor backs up.
        [Theory]
        [InlineData(5)]
        [InlineData(-12)]
        public void StraightTractorFollowsTheTractrix(double bendDeg)
        {
            var rig = new ReversePath.Rig(3.7, 0, 7.63);
            var path = new ReversePath(10, 0.1);
            path.Solve(rig, 0, bendDeg * Deg);
            for (int i = 0; i < path.Count; i++)
                Assert.InRange(Math.Tan(path[i].Bend / 2) - Math.Tan(bendDeg * Deg / 2) * Math.Exp(0.1 * i / 7.63), -5e-5, 5e-5);
        }

        [Theory]
        [InlineData(20)]
        [InlineData(-8)]
        public void BackwardUndoesForward(double steerDeg)
        {
            var path = new ReversePath(8, 0.1);
            path.Solve(Rig, steerDeg * Deg, 6 * Deg, 1);
            var end = path[path.Count - 1];
            path.Solve(Rig, steerDeg * Deg, end.Bend, -1);
            var back = path[path.Count - 1];
            Assert.Equal(6 * Deg, back.Bend, 3);
            Assert.Equal(-end.Yaw, back.Yaw, 3);
            // The way back seen from the first frame ends at its origin.
            double c = Math.Cos(end.Yaw), s = Math.Sin(end.Yaw);
            Assert.Equal(0, end.X + back.X * c + back.Z * s, 2);
            Assert.Equal(0, end.Z - back.X * s + back.Z * c, 2);
        }

        // Every driver's first lesson: when backing up, wheel right sends the trailer rear left.
        [Fact]
        public void WheelRightSendsTheRearLeftAndMirrorsExactly()
        {
            var right = new ReversePath(10, 0.25);
            var left = new ReversePath(10, 0.25);
            right.Solve(Rig, 15 * Deg, 0);
            left.Solve(Rig, -15 * Deg, 0);
            int last = right.Count - 1;
            Assert.True(right[last].Yaw > 0);
            Assert.True(right[last].Point(0, -12).X < -0.5);
            Assert.Equal(right[last].X, -left[last].X, 12);
            Assert.Equal(right[last].Z, left[last].Z, 12);
        }

        [Fact]
        public void FoldingRigStopsTheLineAndStraighteningDoesNot()
        {
            var path = new ReversePath(14, 0.25);
            path.Solve(Rig, 40 * Deg, 60 * Deg * -1);
            Assert.InRange(path.Count, 2, path.Capacity - 1);
            Assert.True(Math.Abs(path[path.Count - 1].Bend) <= ReversePath.MaxBend);
            // Already beyond the limit: pulling forward straightens the rig, so the line stays.
            path.Solve(Rig, 0, 80 * Deg, 1);
            Assert.Equal(path.Capacity, path.Count);
        }

        [Fact]
        public void BadInputGivesNoLine()
        {
            var path = new ReversePath(10, 0.25);
            path.Solve(Rig, double.NaN, 0);
            Assert.Equal(0, path.Count);
            Assert.Throws<ArgumentOutOfRangeException>(() => path[0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReversePath.Rig(0, 0, 1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2.3916)]
        public void LineTellsWhetherTheTrailerWillFit(double yaw)
        {
            var dock = new DockEnvelope.Footprint(776199.73, 589670.93, yaw, 4, 17);
            // Straight in front, 8 m out: fits when the centre is 1.7 m from the middle of the place.
            var box = new DockEnvelope.Footprint(dock.X + 8 * Math.Sin(yaw), dock.Z + 8 * Math.Cos(yaw), yaw, 2.55, 13.6);
            var path = new ReversePath(12, 0.25);
            path.Solve(Rig, 0, 0);
            Assert.Equal(26, path.FirstFit(dock, box, -5.2));   // first step beyond 6.3 m
            path.Solve(Rig, 20 * Deg, 0);
            Assert.Equal(-1, path.FirstFit(dock, box, -5.2));
        }

        [Fact]
        public void SolvingDoesNotAllocate()
        {
            var path = new ReversePath(12, 0.25);
            path.Solve(Rig, 0.1, 0.1);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) path.Solve(Rig, 0.1, 0.0001 * i);
            Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        }
    }
}
