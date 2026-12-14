using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    /// <summary>In-memory DrivingLab column, front to back. Call Step once per fixed tick.</summary>
    public sealed class FollowingController
    {
        // WORKING_VALUE: lab tuning in metres, seconds and m/s.
        public const double Tick = 0.02, Clearance = 2, Cruise = 10;
        const double Acceleration = 2, Braking = 4;
        public sealed class Agent
        {
            public int Id { get; }
            public bool WantsExit { get; set; }
            public double Length { get; }
            public double X { get; internal set; }
            public double Speed { get; internal set; }
            public double Front => X + Length / 2;
            public double Rear => X - Length / 2;
            public Vector3 Position => new Vector3((float)X, 0, DrivingLabLayout.StraightZ);

            internal Agent(int id, double length, double rear)
            {
                Id = id;
                Length = length;
                X = rear + length / 2;
                Speed = Cruise;
            }
        }

        readonly Agent[] agents;
        public int Count => agents.Length;
        public Agent this[int index] => agents[index];
        public double MinimumGap { get; private set; } = double.PositiveInfinity;
        public event Action<int> Stopped;
        public event Action<int> Restarted;

        public FollowingController(double initialGap, params double[] lengths)
        {
            if (lengths == null || lengths.Length == 0)
                throw new ArgumentException("Expected a leader.", nameof(lengths));
            if (!(initialGap >= Clearance) || double.IsInfinity(initialGap))
                throw new ArgumentOutOfRangeException(nameof(initialGap));

            agents = new Agent[lengths.Length];
            double rear = DrivingLabLayout.StraightStartX;
            for (int i = Count - 1; i >= 0; --i)
            {
                if (!(lengths[i] > 0) || rear + lengths[i] > DrivingLabLayout.StraightX1)
                    throw new ArgumentOutOfRangeException(nameof(lengths));
                agents[i] = new Agent(i, lengths[i], rear);
                rear = agents[i].Front + initialGap;
            }
            if (Count > 1) MinimumGap = initialGap;
        }

        public void Step(bool stopLeader)
        {
            // Read the previous tick's rear bumper. Never assume the next car will move.
            double limit = DrivingLabLayout.StraightX1;
            for (int i = 0; i < Count; ++i)
            {
                Agent car = agents[i];
                double room = Math.Max(0, limit - car.Front);
                limit = car.Rear - Clearance;
                double before = car.Speed;
                // Solve v*dt + v?/(2*b) <= room, reserving braking distance after this tick.
                double dv = Braking * Tick;
                double safe = Math.Sqrt(dv * dv + 2 * Braking * room) - dv;
                double target = i == 0 && stopLeader ? 0 : Math.Min(Cruise, safe);
                double speed = Math.Max(before - dv, Math.Min(before + Acceleration * Tick, target));
                // Hard bumper bound also covers initially underspaced moving columns.
                speed = Math.Min(speed, room / Tick);
                car.Speed = speed < 1e-6 ? 0 : speed; // numerical rest threshold (m/s)
                car.X += car.Speed * Tick;
                if (i > 0) MinimumGap = Math.Min(MinimumGap, agents[i - 1].Rear - car.Front);
                if (before > 0 && car.Speed == 0) Stopped?.Invoke(car.Id);
                if (before == 0 && car.Speed > 0) Restarted?.Invoke(car.Id);
            }
        }
    }
}
