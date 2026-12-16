using System;

namespace Game.Gameplay.Traffic
{
    /// <summary>One instance per TrafficTick session. Each waiter has at most one blocker.</summary>
    public sealed class Wave27WaitCycle
    {
        public readonly struct Decision
        {
            public readonly double RequestedSpeed;
            public readonly int? BlockerId;

            public Decision(double requestedSpeed, int? blockerId)
            {
                RequestedSpeed = requestedSpeed;
                BlockerId = blockerId;
            }
        }

        // IDs follow the directed cycle starting at its smallest ID. Copy if retained.
        public delegate void Report(ReadOnlySpan<int> ids, double seconds);

        struct Edge
        {
            public int? Blocker;
            public long Steps;
            public bool Reported;
            public int Next, Visit;
        }

        readonly TrafficTick traffic;
        readonly double threshold;
        readonly Edge[] edges;
        readonly int[] ids;
        long lastTick;

        // Construct after registration. TrafficTick has a fixed roster during observation.
        public Wave27WaitCycle(TrafficTick traffic, double thresholdSeconds)
        {
            this.traffic = traffic ?? throw new ArgumentNullException(nameof(traffic));
            if (!(thresholdSeconds > 0) || double.IsInfinity(thresholdSeconds))
                throw new ArgumentOutOfRangeException(nameof(thresholdSeconds));
            threshold = thresholdSeconds;
            edges = new Edge[traffic.Count];
            ids = new int[traffic.Count];
            lastTick = traffic.Tick;
        }

        static int Find(ReadOnlySpan<TrafficTick.Agent> agents, int id)
        {
            int lo = 0, hi = agents.Length - 1;
            while (lo <= hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (agents[mid].Id == id) return mid;
                if (agents[mid].Id < id) lo = mid + 1;
                else hi = mid - 1;
            }
            return -1;
        }

        // Call after Step with decisions indexed like Resolve. Paused steps are ignored.
        public void Observe(ReadOnlySpan<Decision> decisions, Report report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (traffic.Count != edges.Length || decisions.Length != edges.Length)
                throw new ArgumentException("Expected the original roster and one decision per agent.");
            if (lastTick == traffic.Tick) return;
            bool consecutive = traffic.Tick == lastTick + 1;
            lastTick = traffic.Tick;
            var agents = traffic.Agents;
            for (int i = 0; i < edges.Length; i++)
            {
                ref Edge edge = ref edges[i];
                var d = decisions[i];
                // Published speed is the forward displacement rate for this step.
                int? blocker = d.RequestedSpeed > 0 && agents[i].Speed == 0 &&
                    d.BlockerId != agents[i].Id ? d.BlockerId : null;
                if (!consecutive || blocker == null || blocker != edge.Blocker)
                    edge = default;
                edge.Blocker = blocker;
                edge.Next = blocker.HasValue ? Find(agents, blocker.Value) : -1;
                edge.Visit = 0;
                if (edge.Next >= 0) edge.Steps++;
            }

            for (int i = 0; i < edges.Length; i++)
            {
                int node = i;
                while (node >= 0 && edges[node].Visit == 0)
                {
                    edges[node].Visit = i + 1;
                    node = edges[node].Next;
                }
                if (node < 0 || edges[node].Visit != i + 1) continue;

                // The youngest edge bounds uninterrupted time for the entire cycle.
                int entry = node, first = node;
                long steps = long.MaxValue;
                bool reported = true;
                do
                {
                    first = Math.Min(first, node);
                    steps = Math.Min(steps, edges[node].Steps);
                    reported &= edges[node].Reported;
                    node = edges[node].Next;
                } while (node != entry);
                double seconds = steps * traffic.StepSeconds;
                if (reported || seconds < threshold) continue;

                int count = 0;
                node = first;
                do
                {
                    ids[count++] = agents[node].Id;
                    edges[node].Reported = true;
                    node = edges[node].Next;
                } while (node != first);
                report(ids.AsSpan(0, count), seconds);
            }
        }
    }
}
