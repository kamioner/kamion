using Game.Gameplay.Traffic;
using NUnit.Framework;
using Agent = Game.Gameplay.Traffic.FollowingController.Agent;

namespace Game.Tests
{
    public sealed class B1027Tests
    {
        [Test]
        public void SecondGroupMustWaitForOwnerToExit()
        {
            // WORKING_VALUE: synthetic vehicle dimensions and margin in metres.
            const double length = 5, width = 2, margin = 1;
            var bay = new TrafficBay(length + margin, width + margin, margin);
            var cars = new FollowingController(FollowingController.Clearance, length, length);
            var first = cars[1];
            var second = cars[0]; // Lower ID must not preempt an existing reservation.
            var groupA = new[] { (first, width) };
            var groupB = new[] { (second, width) };

            void State(string stage, Agent owner, bool parked)
            {
                Assert.AreSame(owner, bay.Owner, stage + " Owner");
                Assert.AreEqual(parked, bay.Parked, stage + " Parked");
            }

            State("Initial", null, false);
            first.WantsExit = second.WantsExit = true;
            Assert.AreSame(first, bay.Resolve(groupA), "Resolve A");
            State("Reserved", first, false);
            Assert.AreSame(null, bay.Resolve(groupB), "Resolve B before entry");
            State("After B", first, false);
            Assert.AreEqual(false, second.WantsExit, "Rejected intent");
            Assert.AreEqual(false, bay.Enter(second), "Foreign Enter");
            State("Before Enter", first, false);

            Assert.AreEqual(true, bay.Enter(first), "Enter A");
            State("After Enter", first, true);
            Assert.AreEqual(false, bay.Exit(second), "Foreign Exit");
            State("After foreign Exit", first, true);
            Assert.AreEqual(false, bay.Cancel(first), "Cancel parked A");
            State("After Cancel", first, true);
            Assert.AreEqual(true, bay.Exit(first), "Exit A");
            State("After Exit", null, false);

            second.WantsExit = true;
            Assert.AreSame(second, bay.Resolve(groupB), "Retry B");
            State("Reserved B", second, false);
            Assert.AreSame(null, bay.Resolve(groupB), "Repeat B");
            State("After repeat", second, false);
        }
    }
}
