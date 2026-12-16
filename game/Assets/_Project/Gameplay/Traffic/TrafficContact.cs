using System;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    // Attach to the follower. Register vehicle bodies before simulation, excluding scenery.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficContact : MonoBehaviour
    {
        struct Pair
        {
            public Rigidbody Other;
            public int ColliderPairs;
        }

        Pair[] pairs = Array.Empty<Pair>();
        public event Action<Rigidbody> Started;
        public int ActivePairs { get; private set; }
        public bool Blocked { get; private set; }

        public void Configure(params Rigidbody[] others)
        {
            if (Blocked) throw new InvalidOperationException("Cannot replace occupied pairs");
            var next = new Pair[others.Length];
            for (int i = 0; i < others.Length; i++)
            {
                if (!others[i] || others[i] == GetComponent<Rigidbody>())
                    throw new ArgumentException(nameof(others));
                next[i].Other = others[i];
            }
            pairs = next;
        }

        void OnCollisionEnter(Collision hit) => Change(hit.rigidbody, true);
        void OnCollisionExit(Collision hit) => Change(hit.rigidbody, false);

        // A compound collider can produce several enters and exits for one body.
        void Change(Rigidbody other, bool entering)
        {
            if (!other) return;
            for (int i = 0; i < pairs.Length; i++)
            {
                ref Pair pair = ref pairs[i];
                if (pair.Other != other) continue;
                if (entering)
                {
                    if (++pair.ColliderPairs != 1) return;
                    ActivePairs++;
                    Blocked = true;
                    Started?.Invoke(other);
                }
                else if (pair.ColliderPairs > 0 && --pair.ColliderPairs == 0)
                    ActivePairs--;
                return;
            }
        }

        // Once per fixed step before physics. Include other lane obstacles in stopLine.
        public TrafficPlayer.Occupancy Apply(TrafficPlayer player, TrafficProfiles.Outline rig,
            TrafficBody car, float requestedSpeed, float stopLine = float.PositiveInfinity)
        {
            car.Sample();
            var occupied = player.Project(rig, car.FrontStation);
            float rear = Mathf.Min(occupied.Nearest, stopLine);
            float clearance = (float)FollowingController.Clearance;
            if (ActivePairs == 0 && rear - car.FrontStation > clearance)
                Blocked = false;
            car.Apply((float)FollowingController.Tick, Blocked ? 0 : requestedSpeed, rear, clearance);
            return occupied;
        }
    }
}
