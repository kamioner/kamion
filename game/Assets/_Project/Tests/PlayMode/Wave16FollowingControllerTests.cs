using System;
using System.Collections.Generic;
using Game.Gameplay.Traffic;
using NUnit.Framework;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic lengths, gaps and observation windows.
    public class Wave16FollowingControllerTests
    {
        [Test]
        public void MixedColumnStopsAndRestartsInOrder()
        {
            var line = new FollowingController(18, 5, 16, 4, 8, 12);
            var stops = new List<int>();
            var starts = new List<int>();
            line.Stopped += stops.Add;
            line.Restarted += starts.Add;
            line[2].WantsExit = true;
            double min = double.PositiveInfinity;
            for (int tick = 0; tick < 1500; ++tick)
            {
                line.Step(tick >= 100 && tick < 1000);
                for (int i = 1; i < line.Count; ++i)
                {
                    min = Math.Min(min, line[i - 1].Rear - line[i].Front);
                    if (line[i].Id != i || min < FollowingController.Clearance - 1e-8)
                        Assert.Fail($"tick={tick} agent={i} min={min}");
                }
                if (tick == 999)
                {
                    for (int i = 0; i < line.Count; ++i) Assert.AreEqual(0, line[i].Speed);
                    Assert.IsEmpty(starts);
                }
            }
            TestContext.WriteLine($"min={min:F6} m stops={string.Join(",", stops)} starts={string.Join(",", starts)} tail={line[4].Speed:F3} m/s");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, stops);
            CollectionAssert.AreEqual(stops, starts);
            Assert.AreEqual(min, line.MinimumGap, 1e-8);
            Assert.Greater(line[4].Speed, 0);
            Assert.IsTrue(line[2].WantsExit);
            Assert.AreEqual(Game.Gameplay.DrivingLabLayout.StraightZ, line[2].Position.z);
        }

        [Test]
        public void TightStartAndLaneEndKeepClearance()
        {
            var line = new FollowingController(FollowingController.Clearance, 16, 4);
            for (int i = 0; i < 8000; ++i) line.Step(false);
            Assert.AreEqual(Game.Gameplay.DrivingLabLayout.StraightX1, line[0].Front, 1e-6);
            Assert.AreEqual(0, line[1].Speed);
            Assert.GreaterOrEqual(line.MinimumGap, FollowingController.Clearance - 1e-8);
        }

        [Test]
        public void RejectsInvalidGeometry()
        {
            Assert.Throws<ArgumentException>(() => new FollowingController(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FollowingController(1, 4, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FollowingController(2, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FollowingController(2, 2000));
        }
    }
}
