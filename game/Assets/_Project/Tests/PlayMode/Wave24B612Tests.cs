using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.PlayMode
{
    public sealed class Wave24B612Tests
    {
        // WORKING_VALUE: synthetic straight lanes along +Z, barrier at X = 0.
        const float HalfWidth = 1.75f;
        const int Ego = 10, Across = 20, Ahead = 30;

        sealed class Axis : TrafficBody.IAxis
        {
            readonly float x;
            public Axis(float x) => this.x = x;
            public float Project(Vector2 point) => point.y;
            public Vector2 Point(float station) => new Vector2(x, station);
        }

        static bool Inside(TrafficBody.IAxis axis, Vector2 p)
        {
            Vector2 centre = axis.Point(axis.Project(p));
            return Vector2.Distance(p, centre) <= HalfWidth && p.x * centre.x > 0;
        }

        static int Assign(Vector2 p, TrafficBody.IAxis[] axes)
        {
            bool left = Inside(axes[0], p);
            bool right = Inside(axes[1], p);
            return left == right ? -1 : left ? 0 : 1;
        }

        [Test]
        public void RejectBarrierWrongSideOutsideAndMultipleMatches()
        {
            var axes = new TrafficBody.IAxis[] { new Axis(-1), new Axis(1) };
            Assert.AreEqual(-1, Assign(Vector2.zero, axes));
            Assert.AreEqual(1, Assign(new Vector2(0.25f, 0), axes));
            Assert.AreEqual(-1, Assign(new Vector2(3, 0), axes));
            axes[0] = new Axis(2);
            Assert.AreEqual(-1, Assign(Vector2.right, axes));
        }

        [Test]
        public void ParallelRoadDoesNotSupplyLeader()
        {
            var csv = new StringBuilder("mode,own_ahead,id,x_m,z_m,road,leader_id,gap_m,source\n");
            foreach (bool own in new[] { true, false })
            {
                Probe(own, true, csv);
                Probe(own, false, csv);
            }
            string dir = Path.Combine(Application.dataPath, "../../artifacts/g24-bariera-s25");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "leaders.csv"), csv.ToString());
        }

        // One FollowingController.Tick per fresh snapshot. Read observations before physics.
        static void Probe(bool own, bool shared, StringBuilder csv)
        {
            var axes = new TrafficBody.IAxis[] { new Axis(-2), new Axis(2) };
            var cars = new List<(int id, Vector2 p)> {
                (Across, new Vector2(2, 8)), (Ego, new Vector2(-2, 0))
            };
            if (own) cars.Add((Ahead, new Vector2(-2, 24)));
            var profile = TrafficProfiles.Car;
            var root = new GameObject("B612");
            try
            {
                var groups = new[] { new List<int>(), new List<int>() };
                var roads = new int[cars.Count];
                for (int i = 0; i < cars.Count; i++)
                {
                    roads[i] = Assign(cars[i].p, axes);
                    Assert.That(roads[i], Is.Not.Negative);
                    groups[shared ? 0 : roads[i]].Add(i);
                }

                for (int lane = 0; lane < groups.Length; lane++)
                {
                    var indices = groups[lane];
                    if (indices.Count == 0) continue;
                    var bodies = new TrafficBody[indices.Count];
                    for (int i = 0; i < indices.Count; i++)
                    {
                        var car = cars[indices[i]];
                        var go = new GameObject(car.id.ToString());
                        go.transform.SetParent(root.transform);
                        go.transform.position = new Vector3(car.p.x, 0, car.p.y);
                        var rb = go.AddComponent<Rigidbody>();
                        rb.useGravity = false;
                        bodies[i] = new TrafficBody(rb, profile, axes[lane]);
                    }
                    var column = new TrafficColumn(axes[lane], bodies);
                    column.Step(false);
                    for (int i = 0; i < indices.Count; i++)
                    {
                        int index = indices[i];
                        var car = cars[index];
                        var obs = column[i];
                        int leader = obs.LeaderId == -1 ? -1 : cars[indices[obs.LeaderId]].id;
                        string mode = shared ? "shared" : "split";
                        csv.AppendLine(System.FormattableString.Invariant(
                            $"{mode},{own},{car.id},{car.p.x},{car.p.y},{roads[index]},{leader},{obs.Gap:R},WORKING_VALUE"));
                        if (car.id != Ego) continue;
                        Assert.AreEqual(shared ? Across : own ? Ahead : -1, leader);
                        if (shared || own)
                            Assert.AreEqual((shared ? 8f : 24f) - profile.Length, obs.Gap, 0.001f);
                        else
                            Assert.IsTrue(float.IsPositiveInfinity(obs.Gap));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
