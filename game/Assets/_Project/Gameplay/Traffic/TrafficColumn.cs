using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    /// <summary>One lane, stable registration IDs. Step before each fixed step of physics.</summary>
    public sealed class TrafficColumn
    {
        public readonly struct Observation
        {
            public readonly int LeaderId; // -1 for open road
            public readonly float Gap;
            internal Observation(int leader, float gap) { LeaderId = leader; Gap = gap; }
        }

        readonly TrafficBody.IAxis axis;
        readonly TrafficBody[] bodies;
        readonly float[] rear;
        readonly int[] order;
        readonly Observation[] observations;
        readonly FollowingController controller;
        public Observation this[int id] => observations[id];

        public TrafficColumn(TrafficBody.IAxis lane, params TrafficBody[] vehicles)
        {
            axis = lane ?? throw new ArgumentNullException(nameof(lane));
            if (vehicles == null || vehicles.Length == 0) throw new ArgumentException(nameof(vehicles));
            bodies = (TrafficBody[])vehicles.Clone();
            rear = new float[bodies.Length];
            order = new int[bodies.Length];
            observations = new Observation[bodies.Length];
            var lengths = new double[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                order[i] = i;
                var box = bodies[i].Footprint;
                lengths[i] = Vector2.Distance(box.Front, box.Rear);
            }
            controller = new FollowingController(FollowingController.Clearance, lengths);
        }

        public void Step(bool stopLeader) => Step(stopLeader, Time.fixedDeltaTime);

        // Manual simulations must pass the same interval to Step and PhysicsScene.Simulate.
        public void Step(bool stopLeader, float dt)
        {
            // Index the same physics snapshot front to back. Insertion sort is linear
            // while the column keeps its order. IDs break ties at equal stations.
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i].Sample();
                var box = bodies[i].Footprint;
                rear[i] = Mathf.Min(axis.Project(box.Rear + box.HalfWidth),
                                    axis.Project(box.Rear - box.HalfWidth));
                int j = i;
                while (j > 0 && bodies[order[j - 1]].Station < bodies[i].Station)
                {
                    order[j] = order[j - 1];
                    j--;
                }
                order[j] = i;
            }

            // B-334 reads the previous bumper of each preceding slot. Pack the
            // projected gaps into its straight coordinate system, independent
            // of world position. Slot lengths cancel when measuring each gap.
            double front = DrivingLabLayout.StraightStartX;
            for (int i = bodies.Length - 1; i >= 0; i--)
            {
                int id = order[i];
                var slot = controller[i];
                slot.X = front - slot.Length / 2;
                slot.Speed = bodies[id].Speed;
                int leader = i == 0 ? -1 : order[i - 1];
                float gap = leader < 0 ? float.PositiveInfinity : rear[leader] - bodies[id].FrontStation;
                observations[id] = new Observation(leader, gap);
                if (i > 0) front += gap + controller[i - 1].Length;
            }

            controller.Step(stopLeader);
            for (int i = 0; i < bodies.Length; i++)
            {
                int id = order[i];
                bodies[id].Apply(dt, (float)controller[i].Speed,
                    float.PositiveInfinity, 0); // B-334 alone controls spacing
            }
        }
    }
}
