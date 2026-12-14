using System.Collections;
using System.Collections.Generic;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    // B-444. WORKING_VALUE: synthetic metres, timings, budgets, repetitions and frame limit.
    public class Wave19LapResourcesTests
    {
        const int TimeoutFrames = 600;
        static readonly string[] Id = { "A", "V", "B", "C" };
        static readonly Vector2[] Centre = { new(0,0), new(20,0), new(20,20), new(0,20) };
        readonly Dictionary<Scene, Collider> scenes = new();
        readonly HashSet<BranchDemand.Request> requests = new();
        GameObject host, start;
        NavigationService nav;
        WorldStreamer stream;
        BranchCrossing crossing;
        Collider gate, home;
        int opened, closed, registered, removed, initialScenes;
        double time;

        static TileGraph Ring()
        {
            var tiles = new TileData[4];
            var portals = new PortalData[4];
            string[] side = { "E", "N", "W", "S" };
            for (int i = 0; i < tiles.Length; i++)
            {
                int next = (i + 1) % 4;
                var p = Centre[i];
                var edge = (p + Centre[next]) / 2;
                portals[i] = new PortalData { from = Id[i], to = Id[next], x = edge.x, y = edge.y };
                tiles[i] = new TileData {
                    id = Id[i], xmin = p.x - 10, xmax = p.x + 10, ymin = p.y - 10, ymax = p.y + 10,
                    worldMemoryMB = 1, neighbors = new[] {
                        new NeighborData { id = Id[next], side = side[i] },
                        new NeighborData { id = Id[(i + 3) % 4], side = side[next] }
                    }
                };
            }
            return new TileGraph(new TileGraphData { schema = TileGraph.Schema, tiles = tiles, portals = portals });
        }

        Scene OpenScene(string id)
        {
            var scene = SceneManager.CreateScene("B444-" + id);
            var go = new GameObject(id);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<WorldRegionRoot>().regionId = id;
            scenes.Add(scene, go.AddComponent<BoxCollider>());
            opened++;
            SceneManager.sceneUnloaded += OnUnload;
            registered++;
            return scene;

            void OnUnload(Scene unloaded)
            {
                if (unloaded != scene) return;
                SceneManager.sceneUnloaded -= OnUnload;
                removed++;
                if (scenes.Remove(scene)) closed++;
            }
        }

        void Released(BranchDemand.Request request)
        {
            Assert.IsTrue(requests.Remove(request), "Unknown or duplicate release");
            closed++;
        }

        void Move(Vector2 p)
        {
            host.transform.position = new Vector3(p.x, 0, p.y);
            var axle = new[] { ((double)p.x, (double)p.y) };
            stream.UpdateAxles(axle, axle);
            crossing.Sample(++time, axle);
        }

        IEnumerator WaitFor(System.Func<bool> done, string reason)
        {
            for (int frame = 0; frame < TimeoutFrames; frame++)
            {
                yield return null;
                if (done()) yield break;
            }
            Assert.Fail($"{reason}: scenes={scenes.Count} requests={requests.Count}");
        }

        IEnumerator Portal(int i, bool cancel)
        {
            int next = (i + 1) % 4;
            var request = crossing.Approach(i, gate);
            Assert.NotNull(request);
            Assert.IsTrue(requests.Add(request));
            opened++;
            var approach = Vector2.Lerp(Centre[i], Centre[next], .48f);
            Move(approach);
            yield return WaitFor(() => stream.StateOf(Id[next]) == TileState.Ready, "load " + Id[next]);
            var floor = next == 0 ? home : scenes[SceneManager.GetSceneByName("B444-" + Id[next])];
            Assert.IsTrue(crossing.Loaded(request, floor, time));
            Move(approach);
            Assert.IsFalse(gate.enabled);
            if (cancel)
            {
                crossing.Cancel();
                Assert.IsFalse(requests.Contains(request));
                Assert.IsFalse(crossing.Loaded(request, floor, ++time));
                Move(Centre[i]);
            }
            else
            {
                Move(Centre[next]);
                nav.regionId = Id[next];
            }
            Assert.IsTrue(gate.enabled);
            Assert.AreEqual(nav.regionId, crossing.Current);
            yield return null;
            yield return null;
        }

        bool Drained()
        {
            for (int i = 1; i < Id.Length; i++)
                if (stream.StateOf(Id[i]) != TileState.Unloaded) return false;
            return scenes.Count == 0 && stream.StateOf(Id[0]) == TileState.Ready;
        }

        [UnityTest]
        public IEnumerator SameBoundaryAfterLapsAndCancellation()
        {
            initialScenes = SceneManager.sceneCount;
            var graph = Ring();
            host = new GameObject("B444");
            start = new GameObject(Id[0]);
            var root = start.AddComponent<WorldRegionRoot>();
            root.regionId = Id[0];
            home = start.AddComponent<BoxCollider>();
            gate = host.AddComponent<BoxCollider>();
            nav = host.AddComponent<NavigationService>();
            nav.enabled = false;
            nav.regionId = Id[0];
            var follower = host.AddComponent<NavStreamFollower>();
            follower.enabled = false;
            follower.nav = nav;
            follower.autoTrip = false;
            crossing = host.AddComponent<BranchCrossing>();
            crossing.Init(graph, follower);
            crossing.Released += Released;
            registered++;
            stream = host.AddComponent<WorldStreamer>();
            stream.vehicle = host.transform;
            stream.decideIntervalS = 0;
            stream.settings = new StreamingSettings { maxSpeedMs = 0, marginM = 1, hysteresisM = 1, currentHysteresisM = 0 };
            stream.Init(graph, 0, root, OpenScene);

            for (int pass = 0; pass < 4; pass++)
            {
                bool cancel = pass == 2;
                int before = opened;
                for (int i = 0; i < (cancel ? 1 : Id.Length); i++)
                    yield return Portal(i, cancel);
                yield return WaitFor(Drained, "drain");
                Log(pass == 0 ? "warm" : cancel ? "cancel" : "lap");
                Assert.Greater(opened, before + 1);
                Assert.AreEqual(initialScenes, SceneManager.sceneCount);
                Assert.AreEqual(1, registered - removed);
                Assert.AreEqual(1, requests.Count, "Only the held home request survives");
                Assert.AreEqual(1, opened - closed);
                Assert.AreEqual(Id[0], crossing.Current);
            }
            Object.Destroy(crossing);
            yield return null;
            crossing.Released -= Released;
            removed++;
            Log("shutdown");
            Assert.IsEmpty(requests);
            Assert.AreEqual(opened, closed);
            Assert.AreEqual(registered, removed);
        }

        void Log(string stage) => Debug.Log($"B444 {stage} scenes={SceneManager.sceneCount} " +
            $"subscriptions={registered}/{removed} handles={opened}/{closed} loads={stream.LoadCount}/{stream.UnloadCount}");

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Object.Destroy(host);
            Object.Destroy(start);
            yield return null;
            yield return WaitFor(() => scenes.Count == 0, "teardown");
        }
    }
}
