using System;
using Game.Core.Navigation;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    // One instance per directed two-lane section. Session calls in stable ID order.
    public sealed class TrafficPass
    {
        public enum Phase { Idle, SignalLeft, MovingLeft, Passing, SignalRight, MovingRight }
        public enum Indicator { Off, Left, Right }

        // Full longitudinal envelope, including trailer. Supply both lane entries
        // for straddling neighbours. Stations increase in travel direction.
        public readonly struct Vehicle
        {
            public readonly int Lane;
            public readonly float Rear, Front, Speed;
            public Vehicle(int lane, float rear, float front, float speed)
            {
                Lane = lane;
                Rear = rear;
                Front = front;
                Speed = speed;
            }

            internal bool Valid => (Lane == 0 || Lane == 1) && float.IsFinite(Rear) &&
                float.IsFinite(Front) && Front > Rear && float.IsFinite(Speed);
        }

        // WORKING_VALUE: metres and seconds for the synthetic S8 section.
        public const float Gap = 10;
        const float Notice = 1, Shift = 2;
        readonly RouteGraph graph;
        readonly int directed;
        readonly TrafficLane.Section section;
        float timer, travel;
        public int? Owner { get; private set; }
        public Phase State { get; private set; }
        public bool Brake { get; private set; }
        public float LeftFraction => Mathf.SmoothStep(0, 1, travel / Shift);
        public Indicator Signal => State switch
        {
            Phase.SignalLeft or Phase.MovingLeft => Indicator.Left,
            Phase.SignalRight or Phase.MovingRight => Indicator.Right,
            _ => Indicator.Off
        };

        public TrafficPass(RouteGraph graph, int directed, TrafficLane.Section section)
        {
            this.graph = graph;
            this.directed = directed;
            this.section = section;
        }

        bool Through(int lane, float s) =>
            TrafficLane.TrySample(graph, directed, lane, s, section, out var sample) &&
            sample.Count == 2 && (sample.Mask & RouteGraph.LaneThrough) != 0;

        // With constant snapshot velocities the minimum signed gap is at an endpoint.
        static bool Clear(Vehicle car, Vehicle other, float seconds) =>
            other.Rear - car.Front >= Gap + Mathf.Max(0, car.Speed - other.Speed) * seconds ||
            car.Rear - other.Front >= Gap + Mathf.Max(0, other.Speed - car.Speed) * seconds;

        static bool Free(Vehicle car, ReadOnlySpan<Vehicle> others, int lane, float seconds)
        {
            foreach (var other in others)
                if (!other.Valid || (other.Lane == lane && !Clear(car, other, seconds))) return false;
            return true;
        }

        void Release()
        {
            Owner = null;
            State = Phase.Idle;
            timer = travel = 0;
        }

        // knownEnd stops at the first junction buffer, prohibition or unverified seam.
        // The caller tracks the same rig throughout and applies Brake to longitudinal control.
        public bool Step(int id, Vehicle car, Vehicle rig, ReadOnlySpan<Vehicle> others,
            float knownEnd, float dt)
        {
            if (Owner.HasValue && Owner != id) return false;
            if (!(dt > 0) || !float.IsFinite(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            Brake = false;
            bool starting = State == Phase.Idle || State == Phase.SignalLeft;
            bool valid = car.Valid && rig.Valid && rig.Lane == 1 && car.Speed >= 0 &&
                car.Rear >= 0 && float.IsFinite(knownEnd) && Through(0, car.Front) && Through(1, car.Front);
            float gain = car.Speed - rig.Speed;
            float missing = rig.Front + Gap - car.Rear;
            float catchTime = missing <= 0 ? 0 : gain > 0 ? missing / gain : float.PositiveInfinity;
            float leave = starting ? Notice - timer + Shift : Shift - travel;
            float back = State == Phase.MovingRight ? travel :
                State == Phase.SignalRight ? Notice - timer + travel : Notice + Shift;
            bool returning = State == Phase.SignalRight || State == Phase.MovingRight;
            // gain <= 0 with missing > 0 makes catchTime infinite: the car can no longer catch
            // the rig, so judge the return by the finite back horizon instead of failing every
            // clearance check at +inf (the maneuver then braked on the left lane forever).
            float horizon = returning || float.IsPositiveInfinity(catchTime)
                ? back
                : Mathf.Max(leave, catchTime) + back;
            float end = car.Front + car.Speed * horizon + Gap;
            bool road = valid && end <= knownEnd && Through(0, end) && Through(1, end);
            bool left = road && Free(car, others, 0, horizon);
            bool right = road && Free(car, others, 1, horizon);
            bool canReturn = right && Clear(car, rig, back);

            if (starting)
            {
                if (!left || !right || car.Lane != 1 || gain <= 0 || rig.Speed < 0 ||
                    rig.Rear - car.Front < Gap + gain * leave)
                {
                    Release();
                    return false;
                }
                if (!Owner.HasValue)
                {
                    Owner = id; // atomically reserves the entire pair
                    State = Phase.SignalLeft;
                    return true;
                }
                timer += dt;
                if (timer >= Notice) State = Phase.MovingLeft;
                return true;
            }

            if (!returning)
            {
                bool outbound = State == Phase.MovingLeft;
                if (!left || !right || (outbound && !Clear(car, rig, leave)))
                {
                    if (travel == 0) { Release(); return false; }
                    if (!canReturn) { Brake = true; return true; }
                }
                else if (outbound)
                {
                    travel = Mathf.Min(Shift, travel + dt);
                    if (travel >= Shift) State = Phase.Passing;
                    return true;
                }
                else if (missing > 0 && gain > 0) return true; // gain <= 0: can never catch up, evaluate the return now
                if (!canReturn) { Brake = true; return true; }
                State = Phase.SignalRight;
                timer = 0;
                return true;
            }

            if (!canReturn)
            {
                Brake = true;
                return true;
            }
            if (State == Phase.SignalRight)
            {
                timer += dt;
                if (timer >= Notice) State = Phase.MovingRight;
                return true;
            }
            travel = Mathf.Max(0, travel - dt);
            if (travel == 0) Release();
            return true;
        }
    }
}
