using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core.Navigation;
using Game.Gameplay;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave28B801Tests
    {
        // WORKING_VALUE: all geometry, timing, memory and speeds in this fixture.
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        // EditMode has no Game.UI reference. Supply the output of the planner without loading graphs.
        static object Trip(string branch)
        {
            Type Ui(string name) => Type.GetType("Game.UI.Navigation." + name + ", Game.UI", true);
            var data = Activator.CreateInstance(Ui("NavTripData"));
            data.GetType().GetField("id").SetValue(data, branch);
            data.GetType().GetField("tiles").SetValue(data, new[] { "Maczka", branch });
            var join = Activator.CreateInstance(Ui("NavTripJoin"));
            join.GetType().GetField("from").SetValue(join, "Maczka");
            join.GetType().GetField("to").SetValue(join, branch);
            join.GetType().GetField("side").SetValue(join, branch == "S8" ? "E" : "N");
            var joins = Array.CreateInstance(join.GetType(), 1);
            joins.SetValue(join, 0);
            data.GetType().GetField("joins").SetValue(data, joins);
            Func<string, (bool, double, double)> anchor = _ => (true, 0d, 0d);
            var type = Ui("NavTrip");
            var trip = Activator.CreateInstance(type, data, anchor, false);
            type.GetMethod("SetCurrent").Invoke(trip, new object[] { "Maczka", null });
            var path = new RoutePath(2, 1);
            path.Add(Vector2.zero, 0, 40);
            path.Add(Vector2.up * 1000, 0, 40);
            foreach (var leg in (Array)type.GetField("Legs").GetValue(trip))
            {
                leg.GetType().GetField("Planned").SetValue(leg, true);
                leg.GetType().GetField("Path").SetValue(leg, path);
            }
            type.GetProperty("Combined").SetValue(trip, path);
            type.GetField("m_Next", Private).SetValue(trip, 2);
            return trip;
        }

        [TestCase("S8", 1, false)]
        [TestCase("Tykocin", 2, false)]
        [TestCase("Tykocin", 2, true)]
        [TestCase(null, 0, false)]
        public void SameSchedule(string target, int revision, bool replaceDuringPlanning)
        {
            var host = new GameObject("B801");
            var start = new GameObject("Maczka");
            try
            {
                NeighborData Link(string id, string side) => new NeighborData { id = id, side = side };
                TileData Tile(string id, int x, int y, params NeighborData[] links) => new TileData
                {
                    id = id, xmin = x, ymin = y, xmax = x + 2000, ymax = y + 2000,
                    neighbors = links, worldMemoryMB = 1
                };
                var graph = new TileGraph(new TileGraphData { tiles = new[] {
                    Tile("Maczka", 0, 0, Link("S8","E"), Link("Tykocin","N")),
                    Tile("S8", 2000, 0, Link("Maczka","W")),
                    Tile("Tykocin", 0, 2000, Link("Maczka","S"))
                }});
                var root = start.AddComponent<WorldRegionRoot>();
                root.regionId = "Maczka";
                var ws = host.AddComponent<WorldStreamer>();
                ws.vehicle = host.transform;
                ws.settings = new StreamingSettings { maxSpeedMs = 0, marginM = 100,
                    loadTimeS = 8, activationTimeS = 1, cookTimeS = 1 };
                var reads = new List<string>();
                ws.Init(graph, 0, root, id => { reads.Add(id); return default; });
                var follower = host.AddComponent<NavStreamFollower>();
                var sync = typeof(NavStreamFollower).GetMethod("SyncPlan", Private);
                var decide = typeof(WorldStreamer).GetMethod("Decide", Private);
                RoutePrefetch Plan() => (RoutePrefetch)typeof(NavStreamFollower).GetField("m_Plan", Private).GetValue(follower);
                void Tick(object trip, float meters, bool planning = false)
                {
                    host.transform.position = new Vector3(1000 + meters, 0, 1000);
                    var guide = new NavGuidance { HasRoute = true, OnRoute = true, RouteS = meters };
                    sync.Invoke(follower, new object[] { ws, trip, planning, guide, 10f });
                    decide.Invoke(ws, null);
                }
                var first = target == null ? null : Trip("S8");
                Tick(first, 0, replaceDuringPlanning);
                var old = Plan();
                if (replaceDuringPlanning) Assert.IsNull(old);
                else if (first != null) Assert.AreEqual("S8", ws.NextVisit);
                var last = target == "Tykocin" ? Trip(target) : first;
                Tick(last, 500, last != first);
                if (last != first) Assert.IsNull(ws.NextVisit);
                Tick(last, 599);
                Assert.IsEmpty(reads);
                Assert.AreEqual(target, ws.NextVisit);
                Tick(last, 600);
                if (target == null)
                {
                    Assert.IsNull(Plan());
                    Assert.IsEmpty(reads);
                }
                else
                {
                    CollectionAssert.AreEqual(new[] { target }, reads);
                    Assert.AreEqual(((long)revision, 0, 600d, target), Plan().FirstRequest.Value);
                    if (last != first && old != null) Assert.IsNull(old.FirstRequest);
                    Assert.AreNotEqual(TileState.Ready, ws.StateOf(target));
                }
                reads.Clear();
                Tick(null, 950);
                Assert.IsNull(ws.NextVisit);
                CollectionAssert.AreEqual(new[] { "S8" }, reads);
                TestContext.WriteLine($"GPS={target ?? "-"} revision={revision} speculative@600={target ?? "-"} proximity@950={reads[0]}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(start);
            }
        }
    }
}
