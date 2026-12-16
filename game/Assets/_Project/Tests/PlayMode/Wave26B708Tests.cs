using System;
using Game.Gameplay.Traffic;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave26B708Tests
    {
        // WORKING_VALUE: synthetic dimensions in metres and observation windows in ticks.
        const int Reopen = 400, End = Reopen + 20;

        [Test]
        public void BlockedExitDelaysSingleGrantRegardlessOfRequestOrder()
        {
            var open = Run(0, false);
            var blocked = Run(Reopen, false);
            CollectionAssert.AreEqual(open, Run(0, true));
            CollectionAssert.AreEqual(blocked, Run(Reopen, true));
            Assert.AreEqual(Reopen, blocked[End].release - open[End].release);
        }

        static (int occupant, int release, double firstGap, double secondGap)[] Run(
            int opensAt, bool reverse)
        {
            var bay = new BayQueue(16.5, 3, 0.5);
            // Separate from the approaching column. IDs are local to each controller.
            var exiting = new FollowingController(8, 16, 16)[1];
            exiting.WantsExit = true;
            Assert.AreSame(exiting, bay.Resolve(new[] { (exiting, 2.5) }));

            var line = new FollowingController(8, 16, 16, 16);
            line[0].WantsExit = line[1].WantsExit = line[2].WantsExit = true;
            var requests = new[] { (line[0], 2.5), (line[1], 2.5), (line[2], 2.5) };
            if (reverse) Array.Reverse(requests);

            var trace = new (int, int, double, double)[End + 1];
            int released = -1;
            double minGap = double.PositiveInfinity;
            for (int tick = 0; tick <= End; tick++)
            {
                // Even a matching local ID cannot release another agent's bay.
                Assert.IsFalse(bay.Release(line[1]));
                if (tick == opensAt)
                {
                    Assert.IsTrue(bay.Release(exiting));
                    Assert.IsNull(bay.Occupant);
                    released = tick;
                }

                var grant = bay.Resolve(requests);
                Assert.AreSame(tick == opensAt ? line[0] : null, grant, $"grant at {tick}");
                Assert.AreSame(tick < opensAt ? exiting : line[0], bay.Occupant, $"owner at {tick}");

                // Observe the start of the approach, before the winner leaves the lane.
                line.Step(stopLeader: bay.Occupant == exiting);
                double first = line[0].Rear - line[1].Front;
                double second = line[1].Rear - line[2].Front;
                minGap = Math.Min(minGap, Math.Min(first, second));
                Assert.GreaterOrEqual(minGap, FollowingController.Clearance - 1e-9, $"gap at {tick}");
                trace[tick] = (bay.Occupant.Id, released, first, second);

                if (tick == opensAt - 1)
                    for (int i = 0; i < line.Count; i++)
                        Assert.AreEqual(0, line[i].Speed, $"waiting agent {i}");
                if (tick == opensAt)
                    Assert.Greater(line[0].Speed, 0);
            }

            TestContext.WriteLine($"reverse={reverse} release={released} owner={exiting.Id}->{bay.Occupant.Id} minGap={minGap:R}");
            return trace;
        }
    }
}
