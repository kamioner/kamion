using System;
using Agent = Game.Gameplay.Traffic.FollowingController.Agent;

namespace Game.Gameplay.Traffic
{
    /// <summary>One bay, one column. Resolve the whole tick before diverting any agent.</summary>
    public sealed class BayQueue
    {
        readonly double length, width, margin;
        public Agent Occupant { get; private set; }

        public BayQueue(double length, double width, double margin)
        {
            this.length = length;
            this.width = width;
            this.margin = margin;
        }

        // Only the returned agent may leave the route. An occupied bay grants no new entry.
        public Agent Resolve(ReadOnlySpan<(Agent agent, double width)> requests)
        {
            if (Occupant != null) return null;

            Agent winner = null;
            foreach (var request in requests)
            {
                Agent agent = request.agent;
                if (agent == null || !agent.WantsExit) continue;
                if (!TruckBayFit.Fits(length, width, agent.Length, request.width, margin)) continue;
                if (winner == null || agent.Id < winner.Id) winner = agent;
            }

            Occupant = winner;
            return winner;
        }

        public bool Release(Agent agent)
        {
            if (agent == null || agent != Occupant) return false;
            Occupant = null;
            return true;
        }
    }
}
