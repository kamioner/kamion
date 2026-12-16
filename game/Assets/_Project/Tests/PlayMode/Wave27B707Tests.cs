using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.PlayMode
{
    public class Wave27B707Tests
    {
        // WORKING_VALUE: synthetic XZ junction, SI units, fixed sampling interval.
        const float Radius = 12f, ZoneRadius = 5f, Speed = 5f;
        const double Dt = 0.1;
        const int Steps = 80;
        static readonly Vector2 Center = new Vector2(0, 3);

        // Closest point on the oriented rectangle, including its sides and corners.
        static bool Occupies(TrafficProfiles.Body body)
        {
            var length = body.Front - body.Rear;
            var delta = Center - body.Rear;
            var closest = length * Mathf.Clamp01(Vector2.Dot(delta, length) / length.sqrMagnitude)
                + body.HalfWidth * Mathf.Clamp(Vector2.Dot(delta, body.HalfWidth)
                    / body.HalfWidth.sqrMagnitude, -1, 1);
            return (delta - closest).sqrMagnitude <= ZoneRadius * ZoneRadius;
        }

        [TestCase(1, false)]
        [TestCase(-1, false)]
        [TestCase(1, true)]
        [TestCase(-1, true)]
        public void QueueWaitsForWholeRig(int side, bool empty)
        {
            // WORKING_VALUE: offset the entire turn for the clear-zone control.
            var origin = new Vector2(empty ? side * 30 : 0, 0);
            var truck = new TrafficTick(1, Dt);
            var rig = TrafficProfiles.Truck.Start(truck, new TrafficTick.Agent(1, 0, Speed),
                origin, Vector2.up);
            var lane = new TrafficTick(3, Dt);
            double[] initial = { 7, 0, 14 }; // WORKING_VALUE, indexed by sorted ID
            foreach (int id in new[] { 2, 3, 1 })
                lane.Register(new TrafficTick.Agent(id, initial[id - 1], 0));

            int leadExit = -1, tailExit = -1;
            var starts = new int[initial.Length];
            for (int step = 1; step <= Steps; step++)
            {
                truck.Step(false, (cars, i) => Speed, (cars, requests, i) => requests[i]);
                float distance = (float)truck.Agents[0].S;
                float angle = Mathf.Min(distance / Radius, Mathf.PI / 2);
                var heading = new Vector2(side * Mathf.Sin(angle), Mathf.Cos(angle));
                var arc = Radius * new Vector2(side * (1 - Mathf.Cos(angle)), Mathf.Sin(angle));
                rig.Sample(origin + arc + heading * (distance - Radius * angle), heading);

                bool lead = Occupies(rig.Lead), tail = Occupies(rig.Tail);
                if (step == 1)
                {
                    Assert.That(lead, Is.EqualTo(!empty));
                    Assert.That(tail, Is.EqualTo(!empty));
                }
                if (!lead && leadExit < 0) leadExit = step;
                if (!tail && tailExit < 0) tailExit = step;
                if (tailExit > 0) Assert.That(lead || tail, Is.False, $"Re-entry at {step}");

                lane.Step(false, (cars, i) => Speed, (cars, requests, i) =>
                {
                    if (lead || tail) return 0;
                    foreach (var other in cars)
                        if (other.S > cars[i].S && other.Speed == 0) return 0;
                    return requests[i];
                });

                foreach (var car in lane.Agents)
                {
                    int i = car.Id - 1;
                    if (lead || tail)
                    {
                        Assert.That(car.Speed, Is.Zero);
                        Assert.That(car.S, Is.EqualTo(initial[i]));
                    }
                    if (starts[i] == 0 && car.S > initial[i]) starts[i] = step;
                }
            }

            TestContext.WriteLine($"side={side} empty={empty} firstClear lead={leadExit} tail={tailExit} " +
                $"starts IDs 3,1,2={starts[2]},{starts[0]},{starts[1]}");
            if (!empty)
            {
                Assert.That(leadExit, Is.Positive);
                Assert.That(tailExit, Is.GreaterThan(leadExit));
            }
            int first = empty ? 1 : tailExit;
            Assert.That(new[] { starts[2], starts[0], starts[1] },
                Is.EqualTo(new[] { first, first + 1, first + 2 }));
        }
    }
}
