using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    // B-613, D103. All fixture dimensions, counts and tolerances are WORKING_VALUE.
    public class Wave24B613Tests
    {
        enum Level { Lower, Upper, Unmatched, Tie, Flat }

        sealed class Axis : TrafficBody.IAxis
        {
            public float Project(Vector2 point) => point.y;
            public Vector2 Point(float station) => new Vector2(0, station);
        }

        const float Deck = 6f, PivotHeight = 0.8f;
        const int Steps = 600;
        static readonly Axis Lane = new Axis();

        // Both profiles are horizontal over the entire common XZ segment (Y is frozen by TrafficBody).
        static Level Match(float contact, float lower, float upper)
        {
            float a = Mathf.Abs(contact - lower), b = Mathf.Abs(contact - upper);
            if (Mathf.Min(a, b) > 0.25f) return Level.Unmatched;
            if (Mathf.Abs(a - b) < 0.001f) return Level.Tie;
            return a < b ? Level.Lower : Level.Upper;
        }

        [Test]
        public void RejectMissingAndAmbiguousContacts()
        {
            Assert.AreEqual(Level.Unmatched, Match(3, 0, Deck));
            Assert.AreEqual(Level.Tie, Match(1, 0.9f, 1.1f));
            Assert.AreEqual(Level.Upper, Match(5.9f, 0, Deck));
            Assert.AreEqual(Level.Lower, Match(0.1f, 0, Deck));
        }

        sealed class Car
        {
            public int Id;
            public Rigidbody Rb;
            public TrafficBody Body;
            public float Contact => Rb.position.y - PivotHeight;
        }

        struct Sample
        {
            public int Leader;
            public float Position, Speed;
        }

        sealed class Group
        {
            public readonly List<Car> Cars = new List<Car>();
            public TrafficColumn Column;
            public bool Stop;
        }

        static Sample[,] Run(Scene scene, StreamWriter csv, string name, bool swap,
            bool queue, bool realLeader, bool flat = false)
        {
            var cars = new List<Car>();
            var groups = new Dictionary<Level, Group>();
            var trace = new Sample[Steps, 2];
            void Add(int id, float z, float height)
            {
                var go = new GameObject($"B613-{id}");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.position = new Vector3(0, height + PivotHeight, z);
                go.AddComponent<BoxCollider>().isTrigger = true;
                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity = false;

                cars.Add(new Car { Id = id, Rb = rb, Body = new TrafficBody(rb, TrafficProfiles.Car, Lane) });
            }

            try
            {
                float road = swap ? Deck : 0;
                Add(0, 0, road);
                Add(1, -12, road);
                if (realLeader) Add(2, 42, road);
                if (queue)
                {
                    Add(3, 18, Deck - road);
                    Add(4, 18 + TrafficProfiles.Car.Length + (float)FollowingController.Clearance, Deck - road);
                }

                var physics = scene.GetPhysicsScene();
                for (int tick = 0; tick < Steps; tick++)
                {
                    // Stable membership is required by TrafficColumn. Recheck before every Step.
                    foreach (var group in groups.Values) group.Cars.Clear();
                    foreach (var car in cars)
                    {
                        Level level = flat ? Level.Flat : Match(car.Contact, 0, Deck);
                        if (level == Level.Tie || level == Level.Unmatched)
                            Assert.Fail($"{name}/{tick}/{car.Id}: {level} y={car.Contact}");
                        if (!groups.TryGetValue(level, out var group))
                            groups.Add(level, group = new Group());
                        group.Cars.Add(car);
                    }
                    foreach (var pair in groups)
                    {
                        var group = pair.Value;
                        if (tick == 0)
                        {
                            group.Column = new TrafficColumn(Lane, group.Cars.ConvertAll(c => c.Body).ToArray());
                            group.Stop = group.Cars.Exists(c => c.Id >= 2);
                        }
                        group.Column.Step(group.Stop);
                        for (int i = 0; i < group.Cars.Count; i++)
                        {
                            Car car = group.Cars[i];
                            int local = group.Column[i].LeaderId;
                            int leader = local < 0 ? -1 : group.Cars[local].Id;
                            float z = car.Body.Station, speed = car.Body.Speed;
                            csv.WriteLine(System.FormattableString.Invariant(
                                $"{name},{tick},{car.Id},{car.Contact:R},{pair.Key},{leader},{speed:R},{z:R}"));
                            if (car.Id < 2)
                                trace[tick, car.Id] = new Sample { Leader = leader, Position = z, Speed = speed };
                            else if (!flat)
                                Assert.That(speed, Is.LessThan(0.001f), name);
                        }
                    }
                    physics.Simulate((float)FollowingController.Tick);
                }
                return trace;
            }
            finally
            {
                foreach (var car in cars) Object.DestroyImmediate(car.Rb.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator QueueOnlyAffectsItsOwnLevel()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../artifacts/codex-g24-wiadukt-s25"));
            Directory.CreateDirectory(dir);
            var scene = SceneManager.CreateScene("B613", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            AsyncOperation unload = null;
            try
            {
                using var csv = new StreamWriter(Path.Combine(dir, "traffic.csv"));
                csv.WriteLine("case,tick,id,contact_m,level,leader,speed_m_s,z_m");
                foreach (bool swap in new[] { false, true })
                {
                    string prefix = swap ? "upper" : "lower";
                    var open = Run(scene, csv, prefix + "_open", swap, false, false);
                    var split = Run(scene, csv, prefix + "_queue", swap, true, false);
                    var flat = Run(scene, csv, prefix + "_flat", swap, true, false, true);
                    var stopped = Run(scene, csv, prefix + "_leader", swap, false, true);
                    var both = Run(scene, csv, prefix + "_both", swap, true, true);
                    Compare(open, split, -1);
                    Compare(stopped, both, 2);
                    Assert.AreEqual(3, flat[0, 0].Leader);
                    Assert.Greater(open[Steps - 1, 1].Position, 25);
                    Assert.Less(flat[Steps - 1, 0].Position, 18);
                    Assert.Greater(stopped[Steps - 1, 0].Position, 25);
                    Assert.Less(stopped[Steps - 1, 0].Position, 42);
                    Assert.Less(stopped[Steps - 1, 0].Speed, 0.1f);
                }
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        static void Compare(Sample[,] baseline, Sample[,] actual, int firstLeader)
        {
            for (int tick = 0; tick < Steps; tick++)
            for (int id = 0; id < 2; id++)
            {
                var a = baseline[tick, id];
                var b = actual[tick, id];
                Assert.AreEqual(id == 0 ? firstLeader : 0, a.Leader);
                Assert.AreEqual(a.Leader, b.Leader);
                Assert.AreEqual(a.Position, b.Position, 0.0001f);
                Assert.AreEqual(a.Speed, b.Speed, 0.0001f);
            }
        }
    }
}

