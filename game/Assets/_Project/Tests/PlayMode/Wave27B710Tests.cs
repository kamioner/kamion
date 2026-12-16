using System.Reflection;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using static Game.Gameplay.Traffic.TrafficProfiles;

namespace Game.Tests.PlayMode
{
    public class Wave27B710Tests
    {
        // WORKING_VALUE: prescribed snapshots, SI. No physics integration between samples.
        const float Speed = 5, Dt = .02f, Radius = 30, Tolerance = .001f;
        const int Steps = 400;

        sealed class Lane : TrafficBody.IAxis
        {
            readonly int sign;
            public Lane(int sign) => this.sign = sign;
            public Vector2 Point(float s) => sign == 0 ? new Vector2(0, s) :
                new Vector2(sign * Radius * (1 - Mathf.Cos(s / Radius)), Radius * Mathf.Sin(s / Radius));
            public Vector2 Heading(float s) => sign == 0 ? Vector2.up :
                new Vector2(sign * Mathf.Sin(s / Radius), Mathf.Cos(s / Radius));
            public float Project(Vector2 p) => sign == 0 ? p.y :
                Radius * Mathf.Atan2(p.y, Radius - sign * p.x);
        }

        static Vector3 XZ(Vector2 p) => new Vector3(p.x, 0, p.y);

        static void Pose(Rigidbody rb, Vector2 centre, Vector2 heading)
        {
            rb.position = XZ(centre);
            rb.rotation = Quaternion.LookRotation(XZ(heading));
            rb.linearVelocity = Speed * XZ(heading);
        }

        static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            var edge = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, edge) / edge.sqrMagnitude);
            return Vector2.Distance(p, a + t * edge);
        }

        // Separating axes of the trailer rectangle and car bumper segment.
        // For disjoint shapes the closest pair includes at least one endpoint.
        static float Clearance(Vector2[] box, Vector2 a, Vector2 b)
        {
            bool separated = false;
            float best = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                var p = box[i];
                var q = box[(i + 1) % 4];
                best = Mathf.Min(best, Distance(p, a, b), Distance(a, p, q), Distance(b, p, q));
            }
            foreach (var edge in new[] { box[1] - box[0], box[2] - box[1], b - a })
            {
                var normal = Vector2.Perpendicular(edge);
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                foreach (var p in box)
                {
                    float v = Vector2.Dot(p, normal);
                    lo = Mathf.Min(lo, v);
                    hi = Mathf.Max(hi, v);
                }
                float x = Vector2.Dot(a, normal), y = Vector2.Dot(b, normal);
                separated |= Mathf.Min(x, y) > hi || Mathf.Max(x, y) < lo;
            }
            return separated ? best : 0;
        }

        // TrafficBody accepts rigid profiles only. Match the articulated Tail at each snapshot.
        static Vector3 Measure(int sign, float separation, bool collision)
        {
            var lane = new Lane(sign);
            var ctor = typeof(Outline).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Profile), typeof(Vector2), typeof(Vector2) }, null);
            Assert.That(ctor, Is.Not.Null);
            var truck = (Outline)ctor.Invoke(new object[] { Truck, lane.Point(0), lane.Heading(0) });
            var proxy = RegionalBus;
            proxy.Length = Truck.Length - Truck.Nose + Truck.TrailerFront;
            proxy.Width = Truck.Width;
            proxy.Nose = Truck.Drawbar + Truck.TrailerFront;

            var leader = new GameObject("B710 tail");
            var follower = new GameObject("B710 car");
            try
            {
                var tailRb = leader.AddComponent<Rigidbody>();
                var carRb = follower.AddComponent<Rigidbody>();
                var tailBody = new TrafficBody(tailRb, proxy, lane);
                var carBody = new TrafficBody(carRb, Car, lane);
                var column = new TrafficColumn(lane, tailBody, carBody);
                var minima = Vector3.positiveInfinity;
                for (int i = 0; i <= Steps; i++)
                {
                    float s = i * Speed * Dt;
                    truck.Sample(lane.Point(s), lane.Heading(s));
                    var tail = truck.Tail;
                    Pose(tailRb, (tail.Front + tail.Rear) / 2, (tail.Front - tail.Rear).normalized);
                    float carS = s - separation;
                    var forward = lane.Heading(carS);
                    Pose(carRb, lane.Point(carS), forward);
                    column.Step(false);
                    Assert.That(column[1].LeaderId, Is.EqualTo(0));
                    var actual = tailBody.Footprint;
                    Assert.That(Vector2.Distance(actual.Rear, tail.Rear) +
                        Vector2.Distance(actual.Front, tail.Front) +
                        Vector2.Distance(actual.HalfWidth, tail.HalfWidth), Is.LessThan(Tolerance));

                    var box = new[] { tail.Rear + tail.HalfWidth, tail.Rear - tail.HalfWidth,
                        tail.Front - tail.HalfWidth, tail.Front + tail.HalfWidth };
                    var front = lane.Point(carS) + forward * (Car.Length / 2);
                    var half = Vector2.Perpendicular(forward) * (Car.Width / 2);
                    var a = front + half;
                    var b = front - half;
                    float rear = float.PositiveInfinity;
                    foreach (var corner in box) rear = Mathf.Min(rear, lane.Project(corner));
                    float axis = rear - Mathf.Max(lane.Project(a), lane.Project(b));
                    float gap = column[1].Gap;
                    float distance = Clearance(box, a, b);
                    Assert.That(gap, Is.EqualTo(axis).Within(Tolerance), $"sign={sign} i={i}");
                    minima = Vector3.Min(minima, new Vector3(gap, distance, axis));
                }
                Assert.That(minima.y == 0, Is.EqualTo(collision));
                Assert.That(collision ? minima.x < 0 : minima.x > 0, Is.True);
                return minima;
            }
            finally
            {
                Object.DestroyImmediate(leader);
                Object.DestroyImmediate(follower);
            }
        }

        [TestCase(18f, false)] // WORKING_VALUE hitch to car centre, metres
        [TestCase(13.5f, true)]
        public void CompareTrailerClearance(float separation, bool collision)
        {
            var straight = Measure(0, separation, collision);
            float expected = separation - (Truck.Length - Truck.Nose) - Car.Length / 2;
            Assert.That(straight.x, Is.EqualTo(expected).Within(Tolerance));
            Assert.That(straight.y, Is.EqualTo(Mathf.Max(0, expected)).Within(Tolerance));
            var left = Measure(-1, separation, collision);
            var right = Measure(1, separation, collision);
            void Report(string lane, Vector3 min) => Debug.Log(
                $"B710 separation={separation} lane={lane} min_m(Gap,outline,axis)={min.ToString("F5")} delta_m={(min - straight).ToString("F5")}");
            Report("straight", straight);
            Report("left", left);
            Report("right", right);
            Assert.That(Vector3.Distance(left, right), Is.LessThan(Tolerance));
        }
    }
}
