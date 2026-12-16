using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Gameplay;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class B903Tests
    {
        const string Road = "bialystok-maczka";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        // ADR 0273: one immutable catalogue snapshot per streamer. Revision IDs are WORKING_VALUE.
        sealed class Pack : ITileSceneSource
        {
            readonly HashSet<(string, string, string)> catalog = new HashSet<(string, string, string)>
            {
                (Road, "High", "r1"), (Road, "Low", "r1"), (Road, "High", "r2"),
                ("start", "Low", "r2")
            };
            (string, string, string) acquired;
            public Pack(string revision, bool lowR2Installed)
            {
                Revision = revision;
                if (lowR2Installed) catalog.Add((Road, "Low", "r2"));
            }
            readonly string Revision;
            public Action<bool> Complete;
            public int Requests, Releases;
            public bool IsAvailable(string region, string tier) => catalog.Contains((region, tier, Revision));
            public bool FromPack(string region, string tier) => true;
            public IEnumerator Acquire(string region, string tier, Action<bool> done)
            {
                Assert.IsTrue(IsAvailable(region, tier));
                acquired = (region, tier, Revision);
                Requests++;
                Complete = done;
                yield break;
            }
            public void Release(string region, string tier)
            {
                Assert.IsTrue(IsAvailable(region, tier));
                Assert.AreEqual(acquired, (region, tier, Revision));
                Releases++;
                Assert.LessOrEqual(Releases, Requests);
            }
        }

        sealed class Visit : IDisposable
        {
            readonly GameObject host = new GameObject("B903");
            readonly WorldStreamer streamer;
            readonly object tile;
            public readonly Pack Source;
            public readonly BoxCollider Surface;
            public readonly string Scene;
            public bool Missing => streamer.Policy.IsUnavailable(1);

            public Visit(string tier, string revision, bool installed = true)
            {
                Source = new Pack(revision, installed);
                var root = host.AddComponent<WorldRegionRoot>();
                root.regionId = "start";
                streamer = host.AddComponent<WorldStreamer>();
                streamer.contentTier = StreamingContentChoice.Choose(true, tier, false, true).contentTier;
                streamer.source = Source;
                // WORKING_VALUE geometry. No scene import or physics step.
                streamer.Init(new TileGraph(new TileGraphData
                {
                    schema = TileGraph.Schema,
                    tiles = new[]
                    {
                        new TileData { id = "start", xmax = 2048, ymax = 2048 },
                        new TileData { id = Road, xmin = 2048, xmax = 4096, ymax = 2048 }
                    }
                }), 0, root);
                tile = ((Array)typeof(WorldStreamer).GetField("m_Tiles", Private).GetValue(streamer)).GetValue(1);
                Scene = (string)tile.GetType().GetField("sceneName").GetValue(tile);
                Surface = host.AddComponent<BoxCollider>();
                Surface.enabled = false;
            }

            public IEnumerator Request()
            {
                Assert.IsFalse(Missing);
                var routine = (IEnumerator)typeof(WorldStreamer).GetMethod("AcquireThenLoad", Private)
                    .Invoke(streamer, new[] { tile, Road });
                Assert.IsTrue(routine.MoveNext());
                Assert.IsFalse(((IEnumerator)routine.Current).MoveNext());
                return routine;
            }

            // Substitute a collider for scene activation at the coroutine boundary.
            public void Activate()
            {
                Assert.IsTrue((bool)tile.GetType().GetField("leased").GetValue(tile));
                Surface.enabled = true;
            }

            public void Menu()
            {
                Surface.enabled = false;
                typeof(WorldStreamer).GetMethod("OnDestroy", Private).Invoke(streamer, null);
            }

            public void Dispose() => UnityEngine.Object.DestroyImmediate(host);
        }

        [TestCase("Low", "r2")]
        [TestCase("Low", "r1")]
        [TestCase("High", "r2")]
        [TestCase("High", "r1")]
        public void ReturnToMaczka(string tier, string revision)
        {
            using var first = new Visit("High", "r1");
            using var pending = new Visit("High", "r1");
            using var next = new Visit(tier, revision);
            int ms = 0;
            void Trace(string phase) => TestContext.WriteLine(
                $"{ms}ms {phase} {Road} High/r1 -> {tier}/{revision} scene={(phase == "High" ? first.Scene : next.Scene)} " +
                $"requests={first.Source.Requests},{pending.Source.Requests},{next.Source.Requests} " +
                $"releases={first.Source.Releases},{pending.Source.Releases},{next.Source.Releases} " +
                $"colliders={first.Surface.enabled},{pending.Surface.enabled},{next.Surface.enabled}");

            first.Request();
            first.Source.Complete(true);
            first.Activate();
            Assert.AreEqual("World_bialystok-maczka_High_Tile", first.Scene);
            Trace("High");
            first.Menu();
            Assert.AreEqual(1, first.Source.Releases);
            var late = pending.Request();
            pending.Menu();
            next.Request();
            Trace("menu");
            // P1 load/activation intervals replayed from a shared origin (WORKING_VALUE).
            ms = 1336;
            next.Source.Complete(true);
            Trace("Tykocin load");
            ms += 469;
            next.Activate();
            Trace("Tykocin active");
            Assert.AreEqual(tier == "Low" ? "World_bialystok-maczka_Tile" : first.Scene, next.Scene);
            Assert.AreEqual(1, next.Source.Requests);
            Assert.AreEqual(0, pending.Source.Releases);
            ms = 120773;
            pending.Source.Complete(true);
            Assert.IsFalse(late.MoveNext(), "retired request must never start loading a scene");
            Trace("S8 late");
            ms += 554;
            Trace("S8 activation deadline");
            Assert.AreEqual(1, pending.Source.Releases);
            Assert.AreEqual(0, next.Source.Releases);
            Assert.IsFalse(first.Surface.enabled || pending.Surface.enabled);
            Assert.IsTrue(next.Surface.enabled);
            next.Menu();
            Trace("exit");
            Assert.AreEqual(1, next.Source.Releases);
        }

        [Test]
        public void MissingLowIsUnavailableBeforeAcquire()
        {
            using var visit = new Visit("Low", "r2", false);
            Assert.IsTrue(visit.Source.IsAvailable(Road, "High"));
            Assert.IsTrue(visit.Source.IsAvailable("start", "Low"));
            Assert.IsTrue(visit.Missing);
            TestContext.WriteLine("bialystok-maczka Low/r2 missing before Acquire");
            Assert.AreEqual(0, visit.Source.Requests);
        }
    }
}
