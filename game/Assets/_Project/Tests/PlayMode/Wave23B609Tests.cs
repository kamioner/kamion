using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static System.FormattableString;

namespace Game.Tests
{
    public sealed class Wave23B609Tests
    {
        // WORKING_VALUE: synthetic geometry, timing and detector thresholds.
        const int Seed = 609, Head = 2, Brake = 1500, End = Brake + 1000;
        const int Hold = 5, StableWindow = 50;
        const float Drop = 0.1f, StableRange = 0.05f;

        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => Vector2.up * s;
        }

        sealed class Trace
        {
            public readonly float[,] Speed = new float[End + 1, Head + 1];
            public readonly float[,] Gap = new float[End + 1, Head + 1];
            public readonly float[] Length = new float[Head + 1];
        }

        Scene scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        IEnumerator Drive(Trace trace, bool vanLast, bool brake)
        {
            scene = SceneManager.CreateScene(nameof(Wave23B609Tests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane();
            var random = new System.Random(Seed);
            var bodies = new TrafficBody[Head + 1];
            float rear = 0;
            for (int id = Head; id >= 0; id--)
            {
                var profile = id == (vanLast ? 0 : 1) ? TrafficProfiles.Van : TrafficProfiles.Car;
                trace.Length[id] = profile.Length;
                float front = id == Head ? 0 : rear - 12 - (float)random.NextDouble();
                rear = front - profile.Length;
                var obj = new GameObject($"B609 {id}");
                SceneManager.MoveGameObjectToScene(obj, scene);
                obj.transform.position = Vector3.forward * ((front + rear) / 2);
                obj.AddComponent<BoxCollider>().size = new Vector3(profile.Width, profile.Height, profile.Length);
                bodies[id] = new TrafficBody(obj.AddComponent<Rigidbody>(), profile, lane);
            }

            var column = new TrafficColumn(lane, bodies);
            for (int tick = 0; tick <= End; tick++)
            {
                column.Step(brake && tick >= Brake, (float)FollowingController.Tick);
                // Both observations refer to the snapshot before force integration.
                for (int id = 0; id <= Head; id++)
                {
                    Assert.AreEqual(id == Head ? -1 : id + 1, column[id].LeaderId);
                    trace.Speed[tick, id] = bodies[id].Speed;
                    trace.Gap[tick, id] = column[id].Gap;
                }
                if (tick < End) physics.Simulate((float)FollowingController.Tick);
            }
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        static int Reaction(Trace baseline, Trace run, int id)
        {
            int streak = 0;
            for (int t = 0; t <= End; t++)
            {
                streak = baseline.Speed[t, id] - run.Speed[t, id] >= Drop ? streak + 1 : 0;
                if (streak == Hold) return t - Hold + 1;
            }
            return -1;
        }

        [UnityTest]
        public IEnumerator MixedLengths()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../artifacts/g23-hamowanie-s25"));
            Directory.CreateDirectory(folder);
            var errors = new List<string>();
            using var samples = File.CreateText(Path.Combine(folder, "samples.csv"));
            using var results = File.CreateText(Path.Combine(folder, "reactions.csv"));
            samples.WriteLine("seed,tail,run,tick,id,length_m,stop_command,speed_mps,reference_mps,gap_m");
            results.WriteLine("seed,tail,run,id,length_m,status,tick,delay_s,min_gap_m,stable_range_mps,dt_s,command_tick,drop_mps,hold_ticks,stable_ticks,stable_limit_mps,data");

            foreach (bool vanLast in new[] { false, true })
            {
                string tail = vanLast ? "van" : "car";
                var reference = new Trace();
                var control = new Trace();
                var stop = new Trace();
                var repeat = new Trace();
                yield return Drive(reference, vanLast, false);
                yield return Drive(control, vanLast, false);
                yield return Drive(stop, vanLast, true);
                yield return Drive(repeat, vanLast, true);

                void Report(string name, Trace run, Trace twin, bool braking)
                {
                    int headTick = Reaction(reference, run, Head);
                    for (int id = Head; id >= 0; id--)
                    {
                        string key = $"{tail}/{name}/{id}";
                        float minGap = float.PositiveInfinity, low = float.PositiveInfinity, high = 0;
                        bool same = true;
                        for (int t = 0; t <= End; t++)
                        {
                            float v = run.Speed[t, id], gap = run.Gap[t, id];
                            same &= v == twin.Speed[t, id] && gap == twin.Gap[t, id];
                            minGap = Mathf.Min(minGap, gap);
                            if (t > Brake - StableWindow && t <= Brake)
                            {
                                low = Mathf.Min(low, v);
                                high = Mathf.Max(high, v);
                            }
                            string distance = id == Head ? "" : Invariant($"{gap:R}");
                            samples.WriteLine(Invariant($"{Seed},{tail},{name},{t},{id},{run.Length[id]:R},{(braking && t >= Brake ? 1 : 0)},{v:R},{reference.Speed[t,id]:R},{distance}"));
                        }
                        int tick = Reaction(reference, run, id);
                        string status = tick < 0 ? "NO_REACTION" : "REACTION";
                        string delay = tick < 0 || headTick < 0 ? "" : Invariant($"{(tick - headTick) * FollowingController.Tick:F6}");
                        string minimum = id == Head ? "" : Invariant($"{minGap:R}");
                        results.WriteLine(Invariant($"{Seed},{tail},{name},{id},{run.Length[id]:R},{status},{tick},{delay},{minimum},{high-low:R},{FollowingController.Tick:R},{Brake},{Drop:R},{Hold},{StableWindow},{StableRange:R},WORKING_VALUE"));
                        if (!same) errors.Add(key + " replay mismatch");
                        if (!(minGap >= 0)) errors.Add(key + " invalid gap");
                        if (!(low > 1 && high - low <= StableRange)) errors.Add(key + " unstable");
                        if (braking ? tick <= Brake || tick < headTick : tick >= 0)
                            errors.Add(key + " " + status + " tick=" + tick);
                        if (braking && id == Head && run.Speed[End,id] >= 0.01f)
                            errors.Add(key + " leader did not stop");
                    }
                }

                Report("control", control, reference, false);
                Report("stop", stop, repeat, true);
                Report("repeat", repeat, stop, true);
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
