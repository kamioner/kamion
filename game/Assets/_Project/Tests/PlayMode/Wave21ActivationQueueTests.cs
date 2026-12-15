using System.Collections;
using System.Collections.Generic;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Group = Game.World.Streaming.ActivationQueue.Group;

namespace Game.Tests
{
    public class Wave21ActivationQueueTests
    {
        // WORKING_VALUE: all group costs, limits, route geometry, memory and ETA inputs.
        static Group[] Input(List<string> trace) => new[]
        {
            new Group("A.detail", 3, false, () => trace.Add("A.detail")),
            new Group("B.road", 2, true, () => trace.Add("B.road")),
            new Group("B.detail", 8, false, () => trace.Add("B.detail")),
            new Group("A.road", 3, true, () => trace.Add("A.road")),
            new Group("C.detail", 1, false, () => trace.Add("C.detail"))
        };

        [Test]
        public void FiniteBurstDrainsInStableOrder()
        {
            long Replay(int limit, string[] frames)
            {
                var queue = new ActivationQueue(limit);
                var trace = new List<string>();
                var warnings = new List<string>();
                queue.OverBudget += group => warnings.Add(group.Id);
                foreach (var group in Input(trace)) queue.Enqueue(group);
                long peak = 0;
                for (int i = 0; i < frames.Length; i++)
                {
                    trace.Clear();
                    queue.RunFrame(i);
                    queue.RunFrame(i);
                    string row = $"{queue.FrameCost} {string.Join(",", trace)}";
                    TestContext.WriteLine($"B520 WORKING_VALUE limit={limit} frame={i} units={row}");
                    Assert.AreEqual(frames[i], row);
                    peak = System.Math.Max(peak, queue.FrameCost);
                }
                Assert.Zero(queue.Pending);
                CollectionAssert.AreEqual(limit == 0 ? System.Array.Empty<string>() : new[] { "B.detail" }, warnings);
                return peak;
            }
            long before = Replay(0, new[] { "17 B.road,A.road,A.detail,B.detail,C.detail" });
            long after = Replay(5, new[] { "5 B.road,A.road", "3 A.detail", "8 B.detail", "1 C.detail" });
            Assert.Less(after, before);
        }

        [UnityTest]
        public IEnumerator PrefetchedSeamWaitsForLastGroup()
        {
            TileData Tile(string id, int x, string other, string side) => new TileData
            {
                id = id, xmin = x, xmax = x + 2000, ymin = 0, ymax = 2000, worldMemoryMB = 1,
                neighbors = new[] { new NeighborData { id = other, side = side } }
            };
            var graph = new TileGraph(new TileGraphData
            {
                tiles = new[] { Tile("A", 0, "B", "E"), Tile("B", 2000, "A", "W") }
            });
            var host = new GameObject("B520");
            var start = new GameObject("A");
            Scene scene = default;
            try
            {
                var root = start.AddComponent<WorldRegionRoot>();
                root.regionId = "A";
                var ws = host.AddComponent<WorldStreamer>();
                ws.vehicle = host.transform;
                ws.decideIntervalS = 0;
                ws.settings = new StreamingSettings { maxSpeedMs = 0, marginM = 400 };
                GameObject chunk = null;
                ws.Init(graph, 0, root, id =>
                {
                    scene = SceneManager.CreateScene("B520-" + id);
                    var go = new GameObject(id);
                    SceneManager.MoveGameObjectToScene(go, scene);
                    go.AddComponent<WorldRegionRoot>().regionId = id;
                    chunk = new GameObject("Chunk_0");
                    chunk.transform.SetParent(go.transform);
                    chunk.SetActive(false);
                    return scene;
                });
                var plan = new RoutePrefetch(new[] { "A", "B" }, new double[] { 1300 },
                    new LoadCommitments(1048576), new TileRetryGate(() => 0, 1));
                var trace = new List<string>();
                var queue = new ActivationQueue(5);
                int calls = 0;
                queue.FollowRoute(ws, plan, (id, index) =>
                {
                    Assert.AreEqual("B", id);
                    Assert.Zero(index);
                    calls++;
                    return Input(trace);
                });
                host.transform.position = new Vector3(700, 0, 700);
                plan.UpdateProgress(0, 0, 10, 120773, 554, 8673);
                ws.SendMessage("Update");
                foreach (int count in new[] { 2, 3, 4, 5 })
                {
                    ws.SendMessage("Update");
                    Assert.AreEqual(count, trace.Count);
                    bool ready = count == 5;
                    Assert.AreEqual(ready, chunk.activeSelf);
                    Assert.AreEqual(ready ? TileState.Ready : TileState.Activating, ws.StateOf("B"));
                    Assert.AreEqual(ready, EdgeClosureRules.SeamReady(ws.StateOf("A"), ws.StateOf("B"),
                        ws.FrameOf(graph.IndexOf("B")) != null, false));
                    yield return null;
                }
                Assert.AreEqual(1, calls);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(start);
            }
            yield return null;
            while (scene.IsValid() && scene.isLoaded) yield return null;
        }
    }
}
