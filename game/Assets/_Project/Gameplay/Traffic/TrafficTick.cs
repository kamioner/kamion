using System;

namespace Game.Gameplay.Traffic
{
    /// <summary>Session-owned longitudinal state. Register between steps using persistent IDs.</summary>
    public sealed class TrafficTick
    {
        public readonly struct Agent
        {
            public readonly int Id;
            public readonly double S, Speed; // metres from entry, m/s

            public Agent(int id, double s, double speed)
            {
                Id = id;
                S = s;
                Speed = speed;
            }
        }

        // Both views are ordered by ID (final tie-break) and valid only during the call.
        // Policies supply requested and approved speeds in m/s. Cache delegates outside Step.
        public delegate double Propose(ReadOnlySpan<Agent> snapshot, int index);
        public delegate double Resolve(ReadOnlySpan<Agent> snapshot, ReadOnlySpan<double> requests, int index);

        Agent[] current, next;
        readonly double[] requests;
        bool stepping;

        public int Count { get; private set; }
        public long Tick { get; private set; }
        public double StepSeconds { get; }
        public ReadOnlySpan<Agent> Agents => current.AsSpan(0, Count);

        public TrafficTick(int capacity, double stepSeconds)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (!(stepSeconds > 0) || double.IsInfinity(stepSeconds))
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            StepSeconds = stepSeconds;
            current = new Agent[capacity];
            next = new Agent[capacity];
            requests = new double[capacity];
        }

        static double Check(double value, string name)
        {
            if (!(value >= 0) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(name);
            return value;
        }

        public void Register(Agent agent)
        {
            if (stepping) throw new InvalidOperationException("Registration during a step.");
            Check(agent.S, nameof(agent.S));
            Check(agent.Speed, nameof(agent.Speed));
            int i = 0;
            while (i < Count && current[i].Id < agent.Id) i++;
            if (i < Count && current[i].Id == agent.Id)
                throw new ArgumentException("Duplicate traffic ID.", nameof(agent));
            if (Count == current.Length) throw new InvalidOperationException("Traffic capacity reached.");
            Array.Copy(current, i, current, i + 1, Count - i);
            current[i] = agent;
            Count++;
        }

        public void Step(bool paused, Propose propose, Resolve resolve)
        {
            if (paused) return;
            if (stepping) throw new InvalidOperationException("Nested traffic step.");
            if (propose == null) throw new ArgumentNullException(nameof(propose));
            if (resolve == null) throw new ArgumentNullException(nameof(resolve));
            stepping = true;
            try
            {
                var snapshot = Agents;
                for (int i = 0; i < Count; i++)
                    requests[i] = Check(propose(snapshot, i), nameof(propose));

                var batch = requests.AsSpan(0, Count);
                for (int i = 0; i < Count; i++)
                {
                    var agent = snapshot[i];
                    double speed = Check(resolve(snapshot, batch, i), nameof(resolve));
                    double s = Check(agent.S + StepSeconds * speed, nameof(agent.S));
                    next[i] = new Agent(agent.Id, s, speed);
                }

                // Publish only after the entire batch has succeeded.
                (current, next) = (next, current);
                Tick++;
            }
            finally
            {
                stepping = false;
            }
        }
    }
}
