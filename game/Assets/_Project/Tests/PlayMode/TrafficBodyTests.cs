using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class TrafficBodyTests
    {
        // WORKING_VALUE: synthetic circular lane, obstacle, timing and tolerances.
        const int Seed = 106;
        const float Radius = 32, HalfLane = 1.75f, Clearance = 2, Stop = 50;
        sealed class Arc : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => Radius * Mathf.Atan2(p.y, Radius - p.x);
            public Vector2 Point(float s) => Radius *
                new Vector2(1 - Mathf.Cos(s / Radius), Mathf.Sin(s / Radius));
        }

        static float Offset(Vector2 point) =>
            Mathf.Abs((point - Vector2.right * Radius).magnitude - Radius);

        Scene scene;
        float oldCapture;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            oldCapture = Time.captureDeltaTime;
            scene = SceneManager.CreateScene(nameof(TrafficBodyTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.captureDeltaTime = oldCapture;
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        GameObject Box(string name, Vector3 size, Vector3 position, float angle)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
            obj.AddComponent<BoxCollider>().size = size;
            return obj;
        }

        [UnityTest]
        public IEnumerator ArcStopsWithClearanceAcrossFrameRates()
        {
            var physics = scene.GetPhysicsScene();
            var lane = new Arc();
            var car = TrafficProfiles.Car;
            float dt = Time.fixedDeltaTime;
            Vector2 rear = lane.Point(Stop);
            var rotation = Quaternion.Euler(0, Stop / Radius * Mathf.Rad2Deg, 0);
            Box("Obstacle", new Vector3(2 * HalfLane, 2, 1),
                new Vector3(rear.x, 0, rear.y) + rotation * Vector3.forward * 0.5f,
                Stop / Radius * Mathf.Rad2Deg);

            float previous = 0;
            for (int run = 0; run < 2; run++)
            {
                float offset = (float)new System.Random(Seed).NextDouble() - 0.5f;
                var obj = Box("Car", new Vector3(car.Width, car.Height, car.Length),
                    Vector3.right * offset, 0);
                var rb = obj.AddComponent<Rigidbody>();
                var driver = new TrafficBody(rb, car, lane);
                float worst = 0, peak = 0, gap = 0;
                int ticks = 0, frames = 0;
                int total = Mathf.RoundToInt(12 / dt);
                while (ticks < total)
                {
                    int steps = (ticks < total / 3) == (run == 0) ? 1 : 3;
                    Time.captureDeltaTime = steps * dt;
                    yield return null;
                    frames++;
                    for (int i = 0; i < steps && ticks < total; i++, ticks++)
                    {
                        driver.Apply(dt, 9, Stop, Clearance);
                        physics.Simulate(dt);
                        driver.Sample();
                        var b = driver.Footprint;
                        worst = Mathf.Max(worst, Offset(b.Front + b.HalfWidth),
                            Offset(b.Front - b.HalfWidth), Offset(b.Rear + b.HalfWidth),
                            Offset(b.Rear - b.HalfWidth));
                        peak = Mathf.Max(peak, driver.Speed);
                        gap = Stop - driver.FrontStation;
                        Assert.That(worst, Is.LessThan(HalfLane));
                        Assert.That(gap, Is.GreaterThanOrEqualTo(Clearance));
                        if (ticks >= total - Mathf.RoundToInt(1 / dt))
                            Assert.That(driver.Speed, Is.LessThan(0.01f));
                    }
                }
                Debug.Log($"TrafficBodyTests seed={Seed} run={run} dt={dt:R} ticks={ticks} " +
                    $"frames={frames} peak={peak:F4} maxCorner={worst:F4} gap={gap:F4} " +
                    $"speed={driver.Speed:F5} reason=obstacle");
                Assert.That(peak, Is.GreaterThan(8));
                Assert.That(gap, Is.InRange(Clearance, Clearance + 0.15f));
                if (run > 0) Assert.That(gap, Is.EqualTo(previous).Within(0.01f));
                previous = gap;
                Object.Destroy(obj);
                yield return null;
            }
        }
    }
}
