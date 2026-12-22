using System.Collections;
using System.IO;
using System.Linq;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class Wave23B615Tests
    {
        // WORKING_VALUE: synthetic straight queue, timing, detection and simulated frames.
        const int Seed = 107, Brake = 250, Release = 800, Total = 1050;
        const int UnitsPerTick = 12, Hold = 3;
        const float Threshold = 0.01f;

        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => Vector2.up * s;
        }

        Scene scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        static string Groups(int[] starts) => string.Join(" ", Enumerable.Range(0, starts.Length)
            .GroupBy(id => starts[id]).OrderBy(g => g.Key)
            .Select(g => $"{g.Key}=[{string.Join(",", g)}]"));

        static string Difference(int[] reference, int[] actual)
        {
            // Compare membership at each start tick, including ties.
            foreach (int tick in reference.Union(actual).OrderBy(t => t))
                for (int id = 0; id < reference.Length; id++)
                {
                    if (actual[id] < 0 || reference[id] < 0) return $"no movement id={id}";
                    if ((actual[id] == tick) != (reference[id] == tick))
                        return $"tick={tick} id={id} expected={reference[id]} actual={actual[id]}";
                }
            return null;
        }

        [Test]
        public void ShiftBreaksTie()
        {
            int[] starts = { 820, 820, 801 };
            var shifted = (int[])starts.Clone();
            shifted[1]++;
            Assert.AreEqual("801=[2] 820=[0,1]", Groups(starts));
            Assert.AreEqual("tick=820 id=1 expected=820 actual=821", Difference(starts, shifted));
            shifted[1] = -1;
            Assert.AreEqual("no movement id=1", Difference(starts, shifted));
        }

        [UnityTest]
        public IEnumerator CompareSimulatedFrames()
        {
            string folder = Path.Combine(Application.dataPath, "../../artifacts/g23-ruszanie-s25");
            Directory.CreateDirectory(folder);
            using var csv = new StreamWriter(Path.Combine(folder, "samples.csv"));
            csv.WriteLine("WORKING_VALUE_schedule,seed,dt_s,release,threshold_mps,hold,frame,frame_units,units_per_tick,tick,id,station_m,speed_mps,streak,start_tick");
            int[] reference = null;
            foreach (var plan in new[] { ("single", 12), ("short", 5), ("long", 20), ("stall", 7) })
            {
                scene = SceneManager.CreateScene(nameof(Wave23B615Tests),
                    new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                var physics = scene.GetPhysicsScene();
                var lane = new Lane();
                var random = new System.Random(Seed);
                var bodies = new TrafficBody[3];
                float s = 0;
                for (int id = 0; id < bodies.Length; id++)
                {
                    var profile = id == 1 ? TrafficProfiles.Van : TrafficProfiles.Car;
                    var obj = new GameObject($"Vehicle {id}");
                    SceneManager.MoveGameObjectToScene(obj, scene);
                    obj.transform.position = Vector3.forward * s;
                    obj.AddComponent<BoxCollider>().size = new Vector3(profile.Width, profile.Height, profile.Length);
                    bodies[id] = new TrafficBody(obj.AddComponent<Rigidbody>(), profile, lane);
                    s += 17 + (float)random.NextDouble();
                }

                var column = new TrafficColumn(lane, bodies);
                var starts = Enumerable.Repeat(-1, bodies.Length).ToArray();
                var streak = new int[bodies.Length];
                int tick = 0, remainder = 0, frame = 0;
                bool stalled = false;
                for (int left = Total * UnitsPerTick; left > 0; frame++)
                {
                    int units = plan.Item2;
                    if (plan.Item1 == "stall" && !stalled && tick == Release - 2)
                    {
                        units = 120;
                        stalled = true;
                    }
                    units = Mathf.Min(left, units);
                    left -= units;
                    remainder += units;
                    while (remainder >= UnitsPerTick)
                    {
                        remainder -= UnitsPerTick;
                        column.Step(tick >= Brake && tick < Release, (float)FollowingController.Tick);
                        physics.Simulate((float)FollowingController.Tick);
                        for (int id = 0; id < bodies.Length; id++)
                        {
                            var body = bodies[id];
                            float before = body.Station;
                            body.Sample();
                            float speed = body.Speed;
                            if (tick >= Release - 50 && tick < Release)
                                Assert.Less(speed, Threshold, $"rest tick={tick} id={id}");
                            bool moving = tick >= Release && speed > Threshold && body.Station > before;
                            streak[id] = moving ? streak[id] + 1 : 0;
                            if (streak[id] == Hold && starts[id] < 0) starts[id] = tick - Hold + 1;
                            csv.WriteLine(System.FormattableString.Invariant(
                                $"{plan.Item1},{Seed},{FollowingController.Tick:R},{Release},{Threshold:R},{Hold},{frame},{units},{UnitsPerTick},{tick},{id},{body.Station:R},{speed:R},{streak[id]},{starts[id]}"));
                        }
                        tick++;
                    }
                }
                Assert.AreEqual(Total, tick);
                Assert.AreEqual(0, remainder);
                Assert.AreEqual(plan.Item1 == "stall", stalled);
                Debug.Log($"B615 simulated={plan.Item1} frames={frame} ticks={tick} groups={Groups(starts)}");
                reference ??= starts;
                Assert.IsNull(Difference(reference, starts), plan.Item1);
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
