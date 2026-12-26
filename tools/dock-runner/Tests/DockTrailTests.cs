using System;
using Game.Gameplay;
using Xunit;
using static Game.Gameplay.DockTrail;

namespace DockRunner.Tests
{
    public sealed class DockTrailTests
    {
        readonly DockTrail trail = new DockTrail();
        static Axle At(double z, double x = 0) => new Axle(new Point(x - 1, 0, z), new Point(x + 1, 0, z));

        [Fact]
        public void WrapsClipsAndKeepsBothContactsAtTheEnd()
        {
            for (int i = 0; i <= 8000; i++) trail.Record(At(500000 - i * .125, 700000));
            trail.Record(At(498999.97, 700000), last: true);
            Assert.Equal(50, trail.Length, 7);
            Assert.Equal(499049.97, trail[0].Wheels.Left.Z, 7);
            Assert.Equal(498999.97, trail[trail.Count - 1].Wheels.Right.Z, 7);
            Assert.Equal(700001, trail[0].Wheels.Right.X);
            Assert.Equal(699999, trail[0].Wheels.Left.X);
        }

        [Fact]
        public void CorrectionsAreAtTheStartOfRealPullUps()
        {
            foreach (double z in new[] { 4, 5, 6, 5, 4, 4.13, 4, 3, 3, 3.25, 4, 4.5, 3.5, 2.5, 3, 2, 1, 0 })
                trail.Record(At(z));
            int marked = 0;
            for (int i = 0; i < trail.Count; i++)
                if (trail[i].Correction) Assert.Equal(marked++ == 0 ? 3 : 2.5, trail[i].Wheels.Centre.Z);
            Assert.Equal(2, marked);
            Assert.Equal(12.26, trail.Length, 6);
        }

        [Fact]
        public void RotatedAxleAndDock()
        {
            Axle East(double x) => new Axle(new Point(x, 0, 1.4), new Point(x, 0, -.6));
            trail.Record(East(2));
            trail.Record(East(1));
            trail.Record(East(2));
            Assert.True(trail[1].Correction);
            Assert.True(trail.Tightest(new DockEnvelope.Footprint(0, 0, Math.PI / 2, 4, 17),
                out var point, out double gap, out bool line));
            Assert.True(line);
            Assert.Equal(.6, gap, 6);
            Assert.Equal(1.4, point.Z);
        }

        [Fact]
        public void ClosestRealObstacleAndCorrectionExpireWithDistance()
        {
            trail.Record(At(1));
            trail.Record(At(0), .3, .18);
            trail.Record(At(1), .4, .45);
            Assert.True(trail.Tightest(default, out var wheel, out double gap, out bool line));
            Assert.False(line);
            Assert.Equal(.18, gap);
            Assert.Equal(1, wheel.X);
            for (int i = 2; i <= 50; i++) trail.Record(At(i));
            Assert.True(trail[0].Correction);
            trail.Record(At(50.5));
            Assert.False(trail[0].Correction);
            Assert.True(trail.Tightest(default, out _, out gap, out _));
            Assert.Equal(.4, gap);
            trail.Record(At(51.5));
            Assert.False(trail.Tightest(default, out _, out _, out _));
        }

        [Fact]
        public void StandingTeleportAndRestart()
        {
            trail.Record(At(5));
            for (int i = 0; i < 500; i++) trail.Record(At(5 + .01 * Math.Sin(i)));
            Assert.Equal(1, trail.Count);
            trail.Record(At(4));
            trail.Record(At(22));
            Assert.Equal(0, trail.Length);
            trail.Clear();
            Assert.Equal(0, trail.Count);
        }

        [Fact]
        public void NoDrivingAllocations()
        {
            void Drive()
            {
                for (int i = 0; i < 100000; i++)
                {
                    var w = At(-i * .027);
                    if (trail.NeedsSample(w)) trail.Record(w, .5, .6);
                }
            }
            Drive();
            long start = GC.GetAllocatedBytesForCurrentThread();
            Drive();
            long end = GC.GetAllocatedBytesForCurrentThread();
            Assert.Equal(start, end);
        }
    }
}
