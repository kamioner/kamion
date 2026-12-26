using System;
using Game.Gameplay;
using Xunit;
using Xunit.Abstractions;
using F = Game.Gameplay.DockEnvelope.Footprint;
using Cue = Game.Gameplay.ReverseCoach.Cue;

namespace DockRunner.Tests
{
    public class ReverseCoachTests
    {
        const double Deg = Math.PI / 180, Centre = -5.178;
        static readonly ReversePath.Rig Rig = new ReversePath.Rig(3.7, 0.68, 7.63);
        static readonly F Long = new F(776199.73, 589670.93, -2.3916, 4, 17);
        static readonly F Short = new F(769681.5, 584285, 2.6735, 4, 17);
        readonly ITestOutputHelper log;
        public ReverseCoachTests(ITestOutputHelper log) { this.log = log; }

        static readonly F Dock = new F(0, 0, 0, 4, 17);
        readonly ReverseCoach instructor = new ReverseCoach();
        Cue Read(double x, double z, double bend = 0, double yaw = 0, bool reverse = true, double speed = -1)
            => instructor.Tick(Rig, Centre, Dock, new F(x, z, yaw * Deg, 2.55, 13.6),
                bend * Deg, 0, speed, reverse, 0.05);

        [Fact]
        public void DirectionMeansWheelNotCameraAndDoesNotFlicker()
        {
            Assert.Equal(Cue.Right, Read(1, 16));
            for (int i = 0; i < 10; ++i) Assert.Equal(Cue.Right, Read(-1, 16));
            for (int i = 0; i < 5; ++i) Read(-1, 16);
            Assert.Equal(Cue.Left, Read(-1, 16));
            Assert.Equal(Cue.Stop, Read(0, 1));
            Assert.Equal(Cue.Entering, Read(0, 8));
            Assert.Equal(Cue.None, Read(0, 8, yaw: 179));
        }

        [Fact]
        public void CorrectionSurvivesChangingGearAndEndsWhenUnfolded()
        {
            Assert.Equal(Cue.Unfold, Read(0, 12, 56));
            Assert.Equal(Cue.Unfold, Read(0, 13, 49, reverse: false, speed: 1));
            Assert.Equal(Cue.Resume, Read(0, 14, 25, reverse: false, speed: 1));
            Assert.Equal(Cue.Right, Read(0, 14, 25));
            Assert.Equal(Cue.PullAhead, Read(0, -2));
            instructor.Reset();
            Assert.False(instructor.Pulling);
        }

        [Fact]
        public void NoGuessAwayFromApproachOrOnInvalidInputs()
        {
            Assert.Equal(Cue.None, Read(10, 15));
            Assert.Equal(Cue.None, Read(double.NaN, 15));
            Assert.Equal(Cue.None, Read(0, 15, double.NaN));
            Assert.Equal(Cue.None, Read(0, 15, speed: -5));
            Assert.Equal(Cue.None, Read(0, 15, reverse: false));
            Assert.Equal(Cue.None, Read(0, 15, yaw: 72));
        }

        [Fact]
        public void LostLineClearsNowAndMustBeStableBeforeSpeakingAgain()
        {
            Assert.Equal(Cue.Right, Read(1, 16));
            for (int i = 0; i < 10; ++i)
            {
                Assert.Equal(Cue.None, Read(1, 16, speed: -2.51));
                Assert.Equal(Cue.None, Read(1, 16, speed: -2.49));
            }
            for (int i = 0; i < 7; ++i) Read(1, 16);
            Assert.Equal(Cue.Right, Read(1, 16));
            Assert.Equal(Cue.Unfold, Read(1, 16, 60));
            Assert.Equal(Cue.None, Read(10, 18, 20, reverse: false, speed: 1));
        }

        [Fact]
        public void StopPushingAfterGettingStuckButAllowTakeOffAndPlannedStops()
        {
            Cue Stopped(bool gas) => instructor.Tick(Rig, Centre, Dock, new F(1, 16, 0, 2.55, 13.6),
                0, 0, 0, true, 0.05, gas);
            for (int i = 0; i < 50; i++) Assert.Equal(Cue.Right, Stopped(true));
            Assert.Equal(Cue.Right, Read(1, 16));
            for (int i = 0; i < 50; i++) Assert.Equal(Cue.Right, Stopped(false));
            for (int i = 0; i < 32; i++) Stopped(true);
            Assert.Equal(Cue.Check, Stopped(false));
            Assert.Equal(Cue.Right, Read(1, 16));
            instructor.Reset();
            for (int i = 0; i < 50; i++) Assert.Equal(Cue.Right, Stopped(true));
        }

        [Fact]
        public void NoDrivingAllocations()
        {
            var start = new F(776192.8, 589607.0, 153 * Deg, 2.55, 13.6);
            void Both()
            {
                Read(0, 7);
                instructor.Tick(Rig, Centre, Long, start, 0, 0.2, -1, true, 0.05);
            }
            Both();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 5000; i++) Both();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(0L, bytes);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, false)]
        [InlineData(true, true)]
        [InlineData(false, true)]
        public void FollowOnlyCues(bool winding, bool wide)
        {
            int runs = 0, success = 0, silent = 0, corrections = 0;
            var dock = winding ? Long : Short;
            foreach (double offset in wide ? new[] { -3d, -1.5, 0, 1.5, 3 } : new[] { -1d, -0.5, 0, 0.5, 1 })
            foreach (double angle in wide ? new[] { -15d, -7.5, 0, 7.5, 15 } : new[] { -5d, -2.5, 0, 2.5, 5 })
            foreach (double fold in wide ? new[] { -10d, 0, 10 } : new[] { -5d, 0, 5 })
            foreach (double speed in new[] { 0.8, 1.2 })
            {
                double cab = (winding ? 152.8218 : 153.189) * Deg + angle * Deg;
                double x = (winding ? 776194.852 : 769690.297) + offset * Math.Cos(cab) + Rig.Jaw * Math.Sin(cab);
                double z = (winding ? 589602.933 : 584267.599) - offset * Math.Sin(cab) + Rig.Jaw * Math.Cos(cab);
                double bend = fold * Deg;
                runs++;
                bool trace = offset == 0 && angle == 0 && fold == 0 && speed == 0.8;
                bool parked = Drive(dock, x, z, cab - bend, bend, speed, trace, out bool lost, out bool pulled);
                if (parked) success++;
                else log.WriteLine($"Failed at {offset} {angle} {fold} {speed}");
                if (lost) silent++;
                if (pulled) corrections++;
            }
            log.WriteLine($"Parked {winding} {wide} {success}/{runs}, silent {silent}, runs with pull-ups {corrections}");
            Assert.True(success >= (wide ? 0.5 : 0.9) * runs, $"{success}/{runs}");
        }

        bool Drive(F dock, double x, double z, double yaw, double bend, double speed, bool trace,
            out bool lost, out bool pulled)
        {
            lost = pulled = false;
            const double dt = 0.05;
            var coach = new ReverseCoach();
            var step = new ReversePath(speed * dt, speed * dt);
            var delay = new Cue[6];  // 300 ms reaction, including the final stop
            double wheel = 0;
            int direction = -1;
            Cue last = Cue.None;
            for (int i = 0; i < 3600; i++)
            {
                var box = new F(x + Centre * Math.Sin(yaw), z + Centre * Math.Cos(yaw), yaw, 2.55, 13.6);
                var cue = coach.Tick(Rig, Centre, dock, box, bend, wheel, speed * direction, direction < 0, dt);
                if (trace && cue != last)
                    log.WriteLine($"{i * dt:F1} {cue} wheel {wheel / Deg:F1} bend {bend / Deg:F1} yaw {Math.IEEERemainder(yaw-dock.Yaw, 2*Math.PI)/Deg:F1} rear {DockReading.Measure(dock, box).RearOffsetM:F2}");
                last = cue;
                if (cue == Cue.None) { lost = true; return false; }
                Cue command = delay[i % delay.Length];
                delay[i % delay.Length] = cue;
                if (command == Cue.Stop) return DockEnvelope.Fits(dock, box, 0);
                if (command == Cue.None) continue;
                direction = command == Cue.Unfold || command == Cue.PullAhead ? 1 : -1;
                if (direction > 0) pulled = true;
                double demand = command == Cue.Left ? -40 * Deg : command == Cue.Right ? 40 * Deg : 0;
                wheel += Math.Clamp(demand - wheel, -30 * Deg * dt, 30 * Deg * dt);
                step.Solve(Rig, wheel, bend, direction);
                if (step.Count != 2) return false;
                var pose = step[1];
                x += pose.X * Math.Cos(yaw) + pose.Z * Math.Sin(yaw);
                z += pose.Z * Math.Cos(yaw) - pose.X * Math.Sin(yaw);
                yaw += pose.Yaw;
                bend = pose.Bend;
            }
            return false;
        }
    }
}
