using Game.Gameplay.Traffic;
using NUnit.Framework;
using Agent = Game.Gameplay.Traffic.FollowingController.Agent;

namespace Game.Tests.PlayMode
{
    public sealed class Wave24B614Tests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void MiddleWithdraws_LowestWaitingIdTakesBay(bool reverse)
        {
            // WORKING_VALUE: synthetic gap, vehicle and bay dimensions in metres.
            var column = new FollowingController(5, 6, 6, 6);
            var bay = new BayQueue(12, 4, 0.5);
            Agent front = column[0], middle = column[1], rear = column[2];
            Agent first = reverse ? rear : front;
            Agent second = reverse ? front : rear;
            int tick = 0;

            void Resolve(Agent expected, params Agent[] candidates)
            {
                column.Step(stopLeader: false);
                tick++;
                var requests = new (Agent agent, double width)[candidates.Length];
                for (int i = 0; i < candidates.Length; i++)
                    requests[i] = (candidates[i], 2.0);

                Agent winner = bay.Resolve(requests);
                string ids = string.Join(",", System.Array.ConvertAll(candidates,
                    a => $"{a.Id}:{a.WantsExit}"));
                TestContext.WriteLine($"tick={tick} requests=[{ids}] winner={winner?.Id} Occupant={bay.Occupant?.Id}");
                Assert.That(winner, Is.SameAs(expected));
            }

            void Release(Agent caller, bool expected, Agent remaining)
            {
                bool released = bay.Release(caller);
                TestContext.WriteLine($"tick={tick} Release({caller.Id})={released} Occupant={bay.Occupant?.Id.ToString() ?? "empty"}");
                Assert.That(released, Is.EqualTo(expected));
                Assert.That(bay.Occupant, Is.SameAs(remaining));
            }

            try
            {
                middle.WantsExit = true;
                Resolve(middle, middle);
                Assert.That(bay.Occupant, Is.SameAs(middle));

                front.WantsExit = rear.WantsExit = true;
                Resolve(null, first, second);
                Assert.That(bay.Occupant, Is.SameAs(middle));
                Release(rear, false, middle);
                middle.WantsExit = false;
                Release(middle, true, null);

                Resolve(front, first, second);
                Assert.That(bay.Occupant, Is.SameAs(front));
                Release(middle, false, front);

                // Replay a stale request. Middle has a lower ID than rear but withdrew.
                Release(front, true, null);
                Resolve(rear, middle, rear);
                Assert.That(bay.Occupant, Is.SameAs(rear));
                Assert.That(middle.WantsExit, Is.False);
            }
            finally
            {
                if (bay.Occupant != null) bay.Release(bay.Occupant);
                front.WantsExit = middle.WantsExit = rear.WantsExit = false;
            }
        }
    }
}
