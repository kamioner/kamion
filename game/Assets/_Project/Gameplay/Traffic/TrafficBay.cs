using System;
using Agent = Game.Gameplay.Traffic.FollowingController.Agent;

namespace Game.Gameplay.Traffic
{
    /// <summary>One approach per tick. The session diverts only the new winner.</summary>
    public sealed class TrafficBay
    {
        readonly BayQueue queue;
        public Agent Owner => queue.Occupant;
        public bool Parked { get; private set; }

        public TrafficBay(double length, double width, double margin)
        {
            queue = new BayQueue(length, width, margin);
        }

        // BayQueue checks TruckBayFit before comparing stable IDs. Consume this
        // approach's intent so rejected drivers continue without retrying.
        public Agent Resolve(ReadOnlySpan<(Agent agent, double width)> requests)
        {
            var winner = queue.Resolve(requests);
            foreach (var request in requests)
                if (request.agent != null && request.agent != Owner)
                    request.agent.WantsExit = false;
            return winner;
        }

        public bool Enter(Agent agent)
        {
            if (agent == null || agent != Owner || Parked) return false;
            Parked = true;
            return true;
        }

        public bool Cancel(Agent agent) => !Parked && Release(agent);
        public bool Exit(Agent agent) => Parked && Release(agent);

        bool Release(Agent agent)
        {
            if (!queue.Release(agent)) return false;
            agent.WantsExit = false;
            Parked = false;
            return true;
        }
    }
}
