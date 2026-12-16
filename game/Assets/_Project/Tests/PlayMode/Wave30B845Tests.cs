using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.UI.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave30B845Tests
    {
        // WORKING_VALUE: synthetic ring, cache size and repetitions.
        const int Capacity = 2, Laps = 6;
        const string Home = "bialystok-knyszynska";
        static readonly string[] Plan = { Home, "B", "C", "D", Home };

        static RegionPortal Edge(int i) => new RegionPortal($"edge{i}", new PortalData
        {
            from = Plan[i], to = Plan[i + 1], side = "N"
        });

        // Leave the factory and traversal stack frames before probing weak handles.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static RegionPage Read(string id, List<WeakReference> history)
        {
            int i = Array.IndexOf(Plan, id);
            var page = new RegionPage(id, Edge(i == 0 ? Plan.Length - 2 : i - 1), Edge(i));
            history.Add(new WeakReference(page));
            return page;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Traverse(RegionPageCache cache)
        {
            var cursor = new LapCursor(Plan);
            string current = Home;
            Assert.IsTrue(cursor.TryEnter(current));
            for (int i = 1; i < Plan.Length; i++)
            {
                Assert.AreEqual(RegionStep.Connected, cache.Step(current, TileSide.N, out var next, out _));
                Assert.IsTrue(cursor.TryEnter(next));
                current = next;
            }
            Assert.AreEqual(cursor.FinalVisitIndex, cursor.VisitIndex);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator EvictedPagesAreCollectibleOnEveryReturn()
        {
            var host = new GameObject("B845");
            try
            {
                var nav = NavigationService.Install(host, host.transform, null, host.transform, Home);
                Assert.IsTrue(nav.Ready);
                Assert.Greater(nav.Map.RouteLength, 0f);
                var start = nav.Map.Route[0];
                float length = nav.Map.RouteLength;
                var history = new List<WeakReference>();
                var cache = new RegionPageCache(Capacity, id => Read(id, history));
                for (int lap = 0; lap <= Laps; lap++) // lap zero warms the same cache
                {
                    Traverse(cache);
                    // Unwind the traversal and previous weak-reference probes before
                    // Unity's conservative GC scans the stack for live pages.
                    yield return null;
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();

                    // Every destination misses, so only the newest Capacity loads remain.
                    int live = 0, retained = 0;
                    for (int i = 0; i < history.Count; i++)
                    {
                        if (!history[i].IsAlive) continue;
                        live++;
                        if (i < history.Count - Capacity) retained++;
                    }
                    var map = nav.Map;
                    Assert.IsTrue(nav.Ready);
                    int index = map.NearestRouteIndex(start, -1, out float distance);
                    TestContext.WriteLine($"B845 lap={lap} count={cache.Count} loads={cache.Loads} evictions={cache.Evictions} live={live} retained={retained} index={index} distance={distance} length={map.RouteLength}");
                    Assert.AreEqual(Capacity, cache.Count);
                    Assert.AreEqual(Capacity, cache.Peak);
                    Assert.AreEqual(1 + (lap + 1) * (Plan.Length - 1), cache.Loads);
                    Assert.AreEqual(history.Count - Capacity, cache.Evictions);
                    Assert.AreEqual(0, retained);
                    Assert.AreEqual(Capacity, live);
                    Assert.AreEqual(0, index);
                    Assert.AreEqual(0f, distance);
                    Assert.AreEqual(length, map.RouteLength);
                    GC.KeepAlive(cache);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
