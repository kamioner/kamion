using Game.Gameplay;
using Game.Gameplay.Traffic;
using NUnit.Framework;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic Bialystok outbound parking, dimensions in metres.
    public class Wave16BayQueueTests
    {
        [TestCase(16.5, 3, 0.5, true)]
        [TestCase(16.49, 3, 0.5, false)]
        [TestCase(16.5, 2.99, 0.5, false)]
        [TestCase(16, 2.5, 0, true)]
        [TestCase(16, 2.5, -0.5, false)]
        [TestCase(double.PositiveInfinity, 3, 0.5, false)]
        public void B309BialystokExit(double length, double width, double margin, bool fits)
        {
            Assert.AreEqual(fits, TruckBayFit.Fits(length, width, 16, 2.5, margin));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LastBayGrantsOnceAndCanBeReused(bool reverse)
        {
            var line = new FollowingController(8, 16, 16);
            var bay = new BayQueue(16.5, 3, 0.5);
            line[0].WantsExit = line[1].WantsExit = true;
            var batch = new[] { (line[0], 2.5), (line[1], 2.5) };
            if (reverse) System.Array.Reverse(batch);

            Assert.AreSame(line[0], bay.Resolve(batch));
            Assert.IsFalse(bay.Release(line[1]));
            Assert.IsNull(bay.Resolve(batch));
            Assert.AreSame(line[0], bay.Occupant);
            double previous = line[1].X;
            line.Step(false);
            Assert.Greater(line[1].X, previous);

            line[0].WantsExit = false;
            Assert.IsTrue(bay.Release(line[0]));
            Assert.IsNull(bay.Occupant);
            Assert.AreSame(line[1], bay.Resolve(batch));
            Assert.IsFalse(bay.Release(line[0]));
            Assert.IsTrue(bay.Release(line[1]));
            Assert.IsNull(bay.Occupant);
        }

        [Test]
        public void FilterBeforeBreakingTies()
        {
            var line = new FollowingController(8, 17, 16, 16, 16);
            var bay = new BayQueue(16.5, 3, 0.5);
            line[0].WantsExit = line[1].WantsExit = true;
            var batch = new[] { (line[0], 2.5), (line[1], 2.6), (line[2], 2.5), (line[3], 2.5) };
            Assert.IsNull(bay.Resolve(batch));
            Assert.IsNull(bay.Occupant);
            line[3].WantsExit = true;
            Assert.AreSame(line[3], bay.Resolve(batch));
        }
    }
}
