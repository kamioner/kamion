using System.Collections;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave21RoutePrefetchTests
    {
        // WORKING_VALUE: synthetic fork, distances, speed, safety and memory.
        // Only the two P1 durations come from S24PrefetchWindowTests.
        const int Arrival = 130000, Near = 90000, MiB = 1048576;
        static TileGraph Fork()
        {
            NeighborData Link(string id, string side) => new NeighborData { id = id, side = side };
            TileData Tile(string id, int x, int y, params NeighborData[] links) => new TileData
            {
                id = id, xmin = x, ymin = y, xmax = x + 2000, ymax = y + 2000,
                neighbors = links, worldMemoryMB = 1
            };
            return new TileGraph(new TileGraphData
            {
                tiles = new[]
                {
                    Tile("Maczka", 0, 0, Link("S8","E"), Link("DW671","N")),
                    Tile("S8", 2000, 0, Link("Maczka","W"), Link("Tykocin","N")),
                    Tile("DW671", 0, 2000, Link("Maczka","S"), Link("Tykocin","E")),
                    Tile("Tykocin", 2000, 2000, Link("S8","S"), Link("DW671","W"))
                }
            });
        }

        [UnityTest]
        public IEnumerator ReplayBothBranches()
        {
            foreach (string branch in new[] { "S8", "DW671" })
            {
                yield return Replay(branch, "s8-clear-run", 120773, 554, false);
                yield return Replay(branch, "s8-clear-run", 120773, 554, true);
                yield return Replay(branch, "tykocin-overcast-run", 1336, 469, false);
                yield return Replay(branch, "tykocin-overcast-run", 1336, 469, true);
            }
        }

        static IEnumerator Replay(string branch, string run, int load, int activation, bool prefetch)
        {
            int now = 0, request = -1;
            var host = new GameObject("B516");
            var start = new GameObject("Maczka");
            var ledger = new LoadCommitments(MiB);
            Scene scene = default;
            try
            {
                var root = start.AddComponent<WorldRegionRoot>();
                root.regionId = "Maczka";
                var ws = host.AddComponent<WorldStreamer>();
                ws.vehicle = host.transform;
                ws.decideIntervalS = 0;
                ws.settings = new StreamingSettings { maxSpeedMs = 0, marginM = 400 };
                ws.Init(Fork(), 0, root, id =>
                {
                    Assert.AreEqual(branch, id);
                    Assert.AreEqual(-1, request);
                    request = now;
                    scene = SceneManager.CreateScene("B516-" + id);
                    var go = new GameObject(id);
                    SceneManager.MoveGameObjectToScene(go, scene);
                    go.AddComponent<WorldRegionRoot>().regionId = id;
                    var chunk = new GameObject("Chunk_0");
                    chunk.transform.SetParent(go.transform);
                    chunk.SetActive(false);
                    return scene;
                });
                var plan = new RoutePrefetch(new[] { "Maczka", branch, "Tykocin" },
                    new double[] { 1300, 2000 }, ledger, new TileRetryGate(() => now / 1000d, 1));
                if (prefetch) ws.FollowRoute(plan);
                ws.allowChunk = (_, _) => now >= request + load + activation;
                void Tick(int ms)
                {
                    now = ms;
                    float p = 700 + Mathf.Min(ms, Arrival) / 100f;
                    host.transform.position = branch == "S8" ? new Vector3(p,0,700) : new Vector3(700,0,p);
                    plan.UpdateProgress(0, ms / 100d, 10, load, activation, 8673);
                    ws.SendMessage("Update");
                }
                bool Open() => EdgeClosureRules.SeamReady(ws.StateOf("Maczka"), ws.StateOf(branch),
                    ws.FrameOf(ws.Graph.IndexOf(branch)) != null, false);
                Tick(0);
                bool early = prefetch && run == "s8-clear-run";
                Assert.AreEqual(early ? 0 : -1, request);
                Tick(Near - 100);
                Assert.AreEqual(early ? 0 : -1, request);
                Tick(Near);
                Assert.AreEqual(early ? 0 : Near, request);
                long reserved = ledger.ReservedBytes;
                Assert.AreEqual(early ? MiB : 0, reserved);
                int ready = request + load + activation;
                Tick(ready - 1);
                Assert.IsFalse(Open());
                Assert.AreEqual(TileState.Activating, ws.StateOf(branch));
                Tick(ready);
                Assert.IsTrue(Open());
                Assert.AreEqual(1, ws.LoadCount);
                Assert.AreEqual(0, ledger.ReservedBytes);
                Assert.AreEqual(reserved, ledger.ActiveBytes);
                TestContext.WriteLine($"B516 {run} {branch} prefetch={prefetch} request={request-Arrival} Ready={now-Arrival} reserveMs={Arrival-now} reservedBytes={reserved} gate=closed->open");
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(start);
            }
            yield return null;
            // isLoaded clears before Unity releases the scene name for the next replay.
            while (scene.IsValid()) yield return null;
            Assert.AreEqual(0, ledger.TotalBytes);
        }
    }
}
