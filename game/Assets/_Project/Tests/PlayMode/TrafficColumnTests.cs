using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficColumnTests
    {
        // WORKING_VALUE: synthetic axis, spacing, timings and rest thresholds.
        const int Seed = 107;
        const float Radius = 60;
        sealed class Lane : TrafficBody.IAxis
        {
            public bool Curved;
            public float Project(Vector2 p) => Curved ? Radius * Mathf.Atan2(p.y, Radius - p.x) : p.y;
            public Vector2 Point(float s) => Curved ? Radius *
                new Vector2(1 - Mathf.Cos(s / Radius), Mathf.Sin(s / Radius)) : Vector2.up * s;
        }

        Scene scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest] public IEnumerator Straight() => Run(false);
        [UnityTest] public IEnumerator Arc() => Run(true);

        IEnumerator Run(bool curved)
        {
            scene = SceneManager.CreateScene(nameof(TrafficColumnTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane { Curved = curved };
            var random = new System.Random(Seed);
            var bodies = new TrafficBody[3];
            var boxes = new BoxCollider[3];
            float s = 0;
            // Tail first so registration order cannot stand in for the index.
            for (int i = 0; i < bodies.Length; i++)
            {
                var profile = i == 1 ? TrafficProfiles.Van : TrafficProfiles.Car;
                var obj = new GameObject($"Vehicle {i}");
                SceneManager.MoveGameObjectToScene(obj, scene);
                Vector2 p = lane.Point(s);
                obj.transform.SetPositionAndRotation(new Vector3(p.x, 0, p.y),
                    Quaternion.Euler(0, curved ? s / Radius * Mathf.Rad2Deg : 0, 0));
                boxes[i] = obj.AddComponent<BoxCollider>();
                boxes[i].size = new Vector3(profile.Width, profile.Height, profile.Length);
                bodies[i] = new TrafficBody(obj.AddComponent<Rigidbody>(), profile, lane);
                s += 17 + (float)random.NextDouble();
            }

            var column = new TrafficColumn(lane, bodies);
            const int brake = 250, resume = 800, end = 1050;
            float minGap = float.PositiveInfinity, stoppedAt = 0;
            for (int tick = 0; tick <= end; tick++)
            {
                bool stop = tick >= brake && tick < resume;
                column.Step(stop);
                Assert.That(column[2].LeaderId, Is.EqualTo(-1));
                for (int i = 0; i < 2; i++)
                {
                    Assert.That(column[i].LeaderId, Is.EqualTo(i + 1));
                    Assert.That(column[i].Gap, Is.Positive);
                    minGap = Mathf.Min(minGap, column[i].Gap);
                    for (int j = i + 1; j < bodies.Length; j++)
                    {
                        var a = boxes[i].attachedRigidbody;
                        var b = boxes[j].attachedRigidbody;
                        Assert.IsFalse(Physics.ComputePenetration(boxes[i], a.position, a.rotation,
                            boxes[j], b.position, b.rotation, out _, out _));
                    }
                }
                if (tick == brake || tick == end) Assert.That(bodies[0].Speed, Is.GreaterThan(1));
                if (tick >= resume - 50 && tick <= resume)
                {
                    foreach (var body in bodies) Assert.That(body.Speed, Is.LessThan(0.01f));
                    stoppedAt = bodies[0].Station;
                }
                if (tick % 50 == 0)
                    Debug.Log($"TrafficColumnTests seed={Seed} arc={curved} tick={tick} stop={stop} " +
                        $"id=0 leader={column[0].LeaderId} gap={column[0].Gap:F4} speed={bodies[0].Speed:F4} " +
                        $"id=1 leader={column[1].LeaderId} gap={column[1].Gap:F4} headSpeed={bodies[2].Speed:F4}");
                if (tick < end) physics.Simulate(Time.fixedDeltaTime); // project fixed step (grok-zc-20)
            }
            float travel = bodies[0].Station - stoppedAt;
            Assert.That(travel, Is.GreaterThan(1));
            Debug.Log($"TrafficColumnTests seed={Seed} arc={curved} minGap={minGap:F4} tailTravel={travel:F4} PASS");
            yield return null;
        }
    }
}
