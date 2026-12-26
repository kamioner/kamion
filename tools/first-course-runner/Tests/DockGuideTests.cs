using System;
using Game.Gameplay;
using Xunit;
using G = Game.Gameplay.FirstCourseGuide;

namespace FirstCourseRunner.Tests
{
    public class DockGuideTests
    {
        [Fact]
        public void RetryParksInDriveAndTheYardDriverStillNeedsUnloadConfirmation()
        {
            var guide = new G(G.Status.InProgress, G.Learnt.All);
            var t = new DockTries();
            var o = new G.Observation { Course = true, Dock = G.Dock.BackUp, Tries = t };
            Assert.False(t.CanRetry);
            t.Tick(0, true, false);
            t.Tick(-5, false, false);
            t.Returned();
            o.ParkingBrake = true;
            Assert.Equal(G.Step.ReleaseBrake, guide.Tick(o, 0.1f));
            o.ParkingBrake = false;
            Assert.Equal(G.Step.SelectReverse, guide.Tick(o, 0.1f));
            o.Reverse = true;
            Assert.Equal(G.Step.None, guide.Tick(o, 0.1f));
            Assert.False(t.CanHandOver);
            t.Tick(-5, false, false);
            t.Tick(15, false, false);
            Assert.False(t.CanHandOver);
            t.Returned();
            Assert.True(t.CanHandOver);
            t.GivenAway();
            o.Reverse = false;
            o.ParkingBrake = true;
            Assert.Equal(G.Step.None, guide.Tick(o, 0.1f));
            o.Dock = G.Dock.Ready;
            Assert.Equal(G.Step.ConfirmUnload, guide.Tick(o, 0.1f));
            Assert.False(t.CanRetry);
        }

        [Fact]
        public void FirstAttemptCannotAskForThrottleWithParkingBrakeOn()
        {
            var guide = new G(G.Status.InProgress, G.Learnt.Release | G.Learnt.DriveOff);
            var o = new G.Observation
            {
                Course = true, Dock = G.Dock.BackUp, Tries = new DockTries(),
                ParkingBrake = true, Reverse = true
            };
            Assert.Equal(G.Step.ReleaseBrake, guide.Tick(o, .02f));
            o.ParkingBrake = false;
            Assert.Equal(G.Step.ReverseSlowly, guide.Tick(o, .02f));
            o.ParkingBrake = true;
            Assert.Equal(G.Step.ReleaseBrake, G.Load(guide.Save()).Tick(o, .02f));
        }

        [Fact]
        public void CorrectionsAndRepeatedReturnsDoNotUnlockHandover()
        {
            var t = new DockTries();
            t.Tick(0, true, false);
            for (int i = 0; i < 5; i++)
            {
                t.Tick(-6, false, false);
                t.Tick(20, false, false);
            }
            Assert.Equal(0, t.Failed);
            for (int i = 0; i < 5; i++) t.Returned();
            Assert.Equal(1, t.Failed);
            Assert.False(t.CanHandOver);
        }

        [Fact]
        public void LongPullOutIsACorrectionAndLoadingDoesNotCarryTriesAcross()
        {
            var t = new DockTries();
            t.UseGivenPlace();
            t.Tick(-5, false, false);
            for (int i = 0; i < 100; i++) t.Tick(1, false, false);
            Assert.Equal(0, t.Failed);
            Assert.True(t.CanRetry);
            t.Returned();
            Assert.Equal(1, t.Failed);
            t.Reset();
            Assert.Equal(0, t.Failed);
            Assert.False(t.CanRetry);
        }

        [Fact]
        public void DrivingAndGuidanceShareTheCounterWithoutAllocating()
        {
            var t = new DockTries();
            var guide = new G(G.Status.InProgress);
            var o = new G.Observation { Course = true, Dock = G.Dock.BackUp, Reverse = true, Tries = t };
            t.Tick(0, true, false);
            guide.Tick(o, 0.01f);
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 6000; i++)
            {
                t.Tick(-0.002, false, false);
                guide.Tick(o, 0.01f);
            }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - start);
            Assert.True(t.CanRetry);
            Assert.Equal(G.Step.None, guide.Current);
        }
    }
}
