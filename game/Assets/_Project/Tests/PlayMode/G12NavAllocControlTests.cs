using System.Collections;
using System.Reflection;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using Game.UI.Driving;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class G12NavAllocControlTests
    {
        static RouteGraph Turn()
        {
            var a = Vector2.zero;
            var b = new Vector2(400, 0);
            var c = new Vector2(400, 400);
            var graph = new RouteGraph
            {
                NodePos = new[] { a, b, c, new Vector2(800, 0) }, NodeFlags = new byte[4],
                EdgeFrom = new[] { 0, 1, 1 }, EdgeTo = new[] { 1, 2, 3 },
                EdgeLength = new[] { 400f, 400f, 400f }, EdgeClass = new byte[] { 1, 1, 1 },
                EdgeFlags = new byte[3], EdgeName = new ushort[] { 1, 2, 1 },
                EdgeMaxSpeed = new byte[3], EdgeMaxSpeedOsm = new bool[3],
                EdgeMaxWeightC = new ushort[3], EdgeMaxAxleLoadC = new ushort[3],
                EdgeMaxHeightCm = new ushort[3], EdgeMaxLengthCm = new ushort[3],
                EdgeStart = new[] { 0, 2, 4, 6 }, Points = new[] { a, b, b, c, b, new Vector2(800, 0) },
                Names = new[] { "", "Dolna", "Polna" }
            };
            graph.BuildAdjacency();
            return graph;
        }

        [UnityTest]
        public IEnumerator ZeroGc_ApproachingTurn_WithRecorderControls()
        {
            var host = new GameObject("Synthetic navigation");
            DrivingHud hud = null;
            MiniMapView mini = null;
            try
            {
                var nav = host.AddComponent<NavigationService>();
                nav.enabled = false;
                var graph = Turn();
                nav.SetGraphForTest(graph);
                // SetGraphForTest leaves the map unset. Supply a blank base without loading a region.
                var map = typeof(NavigationService).GetField("m_Map", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(map);
                map.SetValue(nav, new NavMapData { Names = graph.Names, Max = new Vector2(800, 400) });
                var start = new Vector2(10, 0);
                nav.SetPoseForTest(start, 90f, 10f);
                Assert.AreEqual(PlanStatus.Ok, new RoutePlanner(graph).Plan(start, 90f, new Vector2(400, 380), nav.Path));

                hud = DrivingHud.Create(host.AddComponent<Camera>(), new DrivingHudContext(), overlay: true);
                hud.OverrideScreen(new Vector2(2340, 1080), new Rect(94, 0, 2246, 1080), 385f);
                mini = MiniMapView.Create(hud, nav);
                yield return null;
                hud.RefreshNow();
                mini.Relayout(true);
                Assert.IsTrue(mini.Visible);

                void Refresh(int i)
                {
                    nav.StepForTest(new Vector2(10 + i, 0), 90f, 10f, 0.1f);
                    mini.Draw(0.1f);
                }

                for (int i = 0; i < 30; i++) Refresh(i);
                mini.ResetStats();
                var before = nav.Guidance;
                Assert.IsTrue(before.OnRoute && before.Next >= 0);
                Assert.AreEqual(Maneuver.Left, nav.Path.ManType[before.Next]);
                Assert.IsTrue(Recorder.Get("GC.Alloc").isValid, "GC.Alloc recorder unavailable");

                // Keep all three windows synchronous on the same PlayMode thread (ADR 0157).
                byte[] retained = null;
                int empty = GcAllocCounter.Count(() => { });
                int positive = GcAllocCounter.Count(() => retained = new byte[64]);
                System.GC.KeepAlive(retained);
                int samples = GcAllocCounter.Count(() =>
                {
                    for (int i = 30; i < 330; i++) Refresh(i);
                });

                var after = nav.Guidance;
                Debug.Log($"[B-105] GC.Alloc empty={empty} retained64B={positive} HUD={samples} " +
                          $"refreshes={mini.RefreshCount} NextM={before.NextM}->{after.NextM}");
                Assert.Greater(positive, 0, "Recorder missed the retained allocation");
                Assert.AreEqual(0, empty, "Empty window");
                Assert.AreEqual(0, samples, "Guidance and minimap");
                Assert.AreEqual(300, mini.RefreshCount);
                Assert.AreEqual(0, mini.Canvas.Overflow);
                Assert.IsTrue(after.OnRoute && !after.Arrived);
                Assert.AreEqual(before.Next, after.Next);
                Assert.Less(after.NextM, before.NextM);
            }
            finally
            {
                if (mini != null) Object.Destroy(mini.gameObject);
                if (hud != null) Object.Destroy(hud.gameObject);
                Object.Destroy(host);
            }
        }
    }
}
