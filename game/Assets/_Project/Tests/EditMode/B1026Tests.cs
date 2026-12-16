using System;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using Agent = Game.Gameplay.Traffic.FollowingController.Agent;

namespace Game.Tests
{
    public sealed class B1026Tests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void AfterWinnerWithdraws_LowestFittingIdGetsTheBay(bool reverse)
        {
            // WORKING_VALUE: laboratory dimensions and gaps in metres.
            var column = new FollowingController(3, 5, 5, 5, 5);
            var bay = new BayQueue(length: 6, width: 3, margin: 0.5);
            var requests = new (Agent agent, double width)[]
            {
                (column[0], 2),
                (column[1], 3.1), // Too wide even without the margin.
                (column[2], 2.5), // Exact fit including the margin.
                (column[3], 2)
            };
            foreach (var request in requests)
                request.agent.WantsExit = true;
            if (reverse) Array.Reverse(requests);

            var first = bay.Resolve(requests);
            Assert.AreSame(column[0], first);
            Assert.IsFalse(bay.Release(column[3]));
            Assert.AreSame(first, bay.Occupant);
            Assert.IsTrue(bay.Release(first));
            Assert.IsNull(bay.Occupant);

            var remaining = Array.FindAll(requests, request => request.agent != first);
            var next = bay.Resolve(remaining);
            Assert.AreSame(column[2], next);
            Assert.AreSame(next, bay.Occupant);
            Assert.IsNull(bay.Resolve(remaining));
            Assert.AreSame(next, bay.Occupant);
        }
    }
}
