using System;
using Game.Gameplay;
using Xunit;
using F = Game.Gameplay.DockEnvelope.Footprint;
using S = Game.Gameplay.DockReading.State;

namespace DockRunner.Tests
{
    public class DockReadingTests
    {
        const double Deg = Math.PI / 180;

        // A trailer given in dock coordinates, for a dock anywhere on the map (EPSG:2180 metres).
        static DockReading Read(double x, double z, double deg, double dockYaw = -2.3916)
        {
            var dock = new F(776199.73, 589670.93, dockYaw, 4, 17);
            double c = Math.Cos(dockYaw), s = Math.Sin(dockYaw);
            return DockReading.Measure(dock, new F(dock.X + x * c + z * s, dock.Z - x * s + z * c, dockYaw + deg * Deg, 2.55, 13.6));
        }

        [Fact]
        public void StraightInFrontOfTheDock()
        {
            var r = Read(0, 12, 0);
            Assert.Equal(S.Approach, r.Now);
            Assert.Equal(12 + 6.8 - 8.5, r.ToGoM, 6);
            Assert.Equal(0, r.RearOffsetM, 6);
            Assert.Equal(0, r.AngleDeg, 6);
        }

        [Theory]
        [InlineData(0, 0, 0, S.InPlace, true)]
        [InlineData(0.25, 1.6, 0, S.InPlace, true)]
        [InlineData(0.5, 0, 0, S.InPlace, false)]
        [InlineData(0, 0, 4, S.InPlace, false)]
        [InlineData(0.9, 0, 0, S.Approach, false)]
        [InlineData(0, -2, 0, S.TooDeep, false)]
        [InlineData(0, 0, 180, S.WrongWay, false)]
        public void StateMatchesThePlace(double x, double z, double deg, S state, bool perfect)
        {
            var r = Read(x, z, deg);
            Assert.Equal(state, r.Now);
            Assert.Equal(perfect, r.Perfect);
        }

        [Fact]
        public void OffsetIsMeasuredAtTheRear()
        {
            var r = Read(0, 10, 10);
            Assert.Equal(-6.8 * Math.Sin(10 * Deg), r.RearOffsetM, 6);
            Assert.Equal(10, r.AngleDeg, 6);
        }

        // Green on the asphalt must mean exactly what the unloading gate accepts.
        [Fact]
        public void InPlaceIsExactlyTheGate()
        {
            var random = new Random(7);
            int inside = 0;
            for (int i = 0; i < 20000; i++)
            {
                double yaw = random.NextDouble() * 2 * Math.PI;
                var dock = new F(random.NextDouble() * 800000, random.NextDouble() * 600000, yaw, 4, 17);
                var box = new F(dock.X + random.NextDouble() * 4 - 2, dock.Z + random.NextDouble() * 4 - 2,
                    yaw + (random.NextDouble() - .5) * .3, 2.55, 13.6);
                bool fits = DockEnvelope.Fits(dock, box, 0);
                if (fits) inside++;
                var r = DockReading.Measure(dock, box);
                Assert.Equal(fits, r.Now == S.InPlace);
                if (fits) Assert.Equal(0, r.ToGoM);
            }
            Assert.InRange(inside, 500, 19500);
        }

        [Fact]
        public void BrokenInputGivesNoReading() =>
            Assert.Equal(S.None, DockReading.Measure(new F(0, 0, 0, 4, 17), new F(double.NaN, 0, 0, 2.55, 13.6)).Now);

        [Fact]
        public void MeasuringDoesNotAllocate()
        {
            Read(0, 0, 0);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Read(0, i * .01, 1);
            Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        }
    }

    public class DockTriesTests
    {
        static bool Drive(DockTries t, double metres, bool atStart = false)
        {
            bool keep = false;
            for (int i = 0; i < 100; i++) keep = t.Tick(metres / 100, atStart, false);
            return keep;
        }

        [Fact]
        public void PlaceIsTheLastPoseBeforeBackingUp()
        {
            var t = new DockTries();
            Assert.False(Drive(t, 5));             // still on the way to the start
            Assert.True(Drive(t, 3, true));        // in the drawn place: keep the newest pose
            Assert.True(t.Tick(0, true, false));   // standing
            Assert.False(Drive(t, -1, true));
            Assert.True(t.Frozen);
            Assert.False(Drive(t, 1, true));       // a correction does not move it
            Assert.False(t.CanRetry);              // one metre is not a try yet
        }

        [Fact]
        public void RollingBackALittleKeepsThePlaceFresh()
        {
            var t = new DockTries();
            Drive(t, 1, true);
            Drive(t, -0.2, true);
            Assert.False(t.Frozen);
            Assert.True(Drive(t, 1, true));
        }

        [Fact]
        public void RetryCountsOnlyARealTry()
        {
            var t = new DockTries();
            Drive(t, 1, true);
            Drive(t, -5);
            Assert.True(t.CanRetry);
            Assert.False(t.CanHandOver);
            t.Returned();
            Assert.Equal(1, t.Failed);
            Assert.True(t.CanRetry);
            t.Returned();                          // pressed twice in the starting place
            Assert.Equal(1, t.Failed);
            Assert.False(t.CanHandOver);
            Drive(t, -5);
            t.Returned();
            Assert.True(t.CanHandOver);
            Assert.Equal(3, t.Current);
            t.GivenAway();
            Assert.True(t.HandedOver);
            Assert.False(t.CanRetry);
            Assert.False(t.CanHandOver);
        }

        [Fact]
        public void PullForwardNeverEndsTheTry()
        {
            var t = new DockTries();
            Drive(t, 1, true);
            Drive(t, -10);
            Drive(t, 8);
            Drive(t, -4);
            Assert.Equal(0, t.Failed);
            Drive(t, 13);
            Assert.Equal(0, t.Failed);
            Assert.True(t.CanRetry);
            t.Returned();
            Assert.Equal(1, t.Failed);
            Assert.True(t.Frozen);
        }

        [Fact]
        public void ParkedTrailerEndsCounting()
        {
            var t = new DockTries();
            Drive(t, 1, true);
            Drive(t, -10);
            for (int i = 0; i < 100; i++) Assert.False(t.Tick(1, true, true));
            Assert.Equal(1, t.Current);
        }

        [Fact]
        public void GivenPlaceOpensTheWayBack()
        {
            var t = new DockTries();
            Drive(t, -6);
            Assert.False(t.CanRetry);
            t.UseGivenPlace();
            Assert.True(t.CanRetry);
        }

        [Fact]
        public void NewDeliveryStartsClean()
        {
            var t = new DockTries();
            Drive(t, 1, true);
            Drive(t, -6);
            t.Returned();
            t.Reset();
            Assert.False(t.Frozen);
            Assert.Equal(1, t.Current);
            Assert.False(t.CanRetry);
            Assert.Throws<InvalidOperationException>(() => t.Returned());
            Assert.Throws<InvalidOperationException>(() => t.GivenAway());
        }
    }
}
