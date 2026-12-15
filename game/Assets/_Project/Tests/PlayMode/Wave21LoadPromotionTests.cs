using System.Collections;
using System.Reflection;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave21LoadPromotionTests
    {
        // WORKING_VALUE: synthetic fork, axle samples, cost, deadline and priority.
        sealed class Packs : ITileSceneSource
        {
            public int acquired, released;
            public bool IsAvailable(string id, string tier) => true;
            public bool FromPack(string id, string tier) => true;
            public IEnumerator Acquire(string id, string tier, System.Action<bool> done)
            {
                acquired++;
                done(true);
                yield break;
            }
            public void Release(string id, string tier) => released++;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ReturnBeforeActivation([Values(false, true)] bool promote)
        {
            TileData Tile(string id, int x, int y) => new TileData
            {
                id = id, xmin = x, ymin = y, xmax = x + 2000, ymax = y + 2000,
                worldMemoryMB = 1, neighbors = new NeighborData[0]
            };
            var graph = new TileGraph(new TileGraphData { tiles = new[]
                { Tile("Tykocin",0,0), Tile("A",2000,0), Tile("B",0,2000) } });
            var host = new GameObject("B517");
            var start = new GameObject("Tykocin");
            var packs = new Packs();
            var ledger = new LoadCommitments(1048576);
            var ws = host.AddComponent<WorldStreamer>();
            // As in WorldStreamingPlayModeTests, use a built-in scene for real async IO.
            void SupplyRoot(Scene scene, LoadSceneMode mode)
            {
                if (scene.name != "Boot" || mode != LoadSceneMode.Additive) return;
                var go = new GameObject("A");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<WorldRegionRoot>().regionId = "A";
            }
            SceneManager.sceneLoaded += SupplyRoot;
            try
            {
                ws.enabled = false;
                ws.source = packs;
                ws.vehicle = host.transform;
                host.transform.position = new Vector3(700,0,700);
                ws.settings = new StreamingSettings { maxSpeedMs = 0 };
                ws.decideIntervalS = 0;
                var root = start.AddComponent<WorldRegionRoot>();
                root.regionId = "Tykocin";
                ws.Init(graph, 0, root, null);
                object Field(string name) => typeof(WorldStreamer).GetField(name,
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ws);
                var tile = ((System.Array)Field("m_Tiles")).GetValue(1);
                tile.GetType().GetField("sceneName").SetValue(tile, "Boot");
                AsyncOperation Read() => (AsyncOperation)tile.GetType().GetField("op").GetValue(tile);
                using var promotion = promote ? new LoadPromotion(ws) : null;
                long Select(string id)
                {
                    var route = new RoutePrefetch(new[] { "Tykocin", id }, new double[] { 1300 },
                        ledger, new TileRetryGate(() => 0, 1));
                    route.UpdateProgress(0, 0, 10, 130000, 0, 0);
                    ws.FollowRoute(route);
                    ws.SendMessage("Update");
                    Assert.AreEqual(id, ws.NextVisit);
                    return ((BranchDemand)Field("m_Demand")).Revision;
                }
                long first = Select("A");
                while (Read() == null) yield return null;
                var op = Read();
                int before = op.priority;
                long second = Select("B");
                Assert.AreEqual(before, op.priority);
                long third = Select("A");
                Assert.Less(first, second);
                Assert.Less(second, third);
                Assert.AreSame(op, Read());
                Assert.IsFalse(op.isDone);
                int after = op.priority;
                Assert.AreEqual(promote ? 1 : before, after);
                Assert.AreEqual(1048576, ledger.ReservedBytes);
                ws.enabled = true;
                while (ws.StateOf("A") != TileState.Ready) yield return null;
                var inside = new[] { (2100d,700d) };
                var outside = new[] { (700d,700d) };
                ws.UpdateAxles(inside, inside);
                ws.FollowLap(new[] { "Tykocin" });
                ws.SendMessage("Update");
                Assert.AreEqual(TileState.Ready, ws.StateOf("A"));
                ws.UpdateAxles(outside, inside);
                ws.SendMessage("Update");
                int cab = packs.released;
                Assert.AreEqual(0, cab);
                Assert.AreEqual(TileState.Ready, ws.StateOf("A"));
                ws.UpdateAxles(outside, outside);
                ws.SendMessage("Update");
                Assert.AreEqual(TileState.Unloading, ws.StateOf("A"));
                while (ws.StateOf("A") != TileState.Unloaded) yield return null;
                TestContext.WriteLine($"B517 promote={promote} A{first}-B{second}-A{third} priority={before}->{after} LoadSceneAsync={ws.LoadCount} Acquire={packs.acquired} ReleaseCab={cab} ReleaseLast={packs.released}");
                Assert.AreEqual(1, ws.LoadCount);
                Assert.AreEqual(1, packs.acquired);
                Assert.AreEqual(1, packs.released);
                Assert.AreEqual(0, ledger.TotalBytes);
            }
            finally
            {
                SceneManager.sceneLoaded -= SupplyRoot;
                Object.Destroy(host);
                Object.Destroy(start);
            }
            yield return null;
        }
    }
}
