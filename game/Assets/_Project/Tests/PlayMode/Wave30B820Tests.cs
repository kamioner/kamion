using System.Linq;
using System.Reflection;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic region IDs, metre coordinates, GPS cadence and speed.
    public class Wave30B820Tests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly string[] Plan = { "A", "B", "C", "A" };

        [Test]
        public void RejoinAndRepeatMatchControlThroughFinalA()
        {
            var control = Drive("AABCCA", new[] { 0, 0, 1, 2, 2, 3 });
            var detour = Drive("AAXCCA", new[] { 0, 0, -1, 2, 2, 3 });
            CollectionAssert.AreEqual(control.Skip(3), detour.Skip(3));
            Assert.AreEqual(detour[3], detour[4]);
        }

        [Test, Explicit("B-820: FullMapView.SyncVisits receives every planned leg, including skipped B")]
        public void SkippedBDisappearsFromMap()
        {
            Drive("AAXCCA", new[] { 0, 0, -1, 2, 2, 3 }, true);
        }

        static string[] Drive(string samples, int[] expected, bool checkSkipped = false)
        {
            var previous = EventSystem.current;
            var host = new GameObject("B820");
            FullMapView map = null;
            try
            {
                var nav = host.AddComponent<NavigationService>();
                nav.regionId = "A";
                var graph = new RouteGraph { NodePos = new[] { Vector2.zero }, NodeFlags = new byte[1],
                    Names = new[] { "" }, EdgeStart = new[] { 0 } };
                graph.BuildAdjacency();
                nav.SetGraphForTest(graph);
                typeof(NavigationService).GetField("m_Map", Private).SetValue(nav, new NavMapData { Names = graph.Names });
                var data = new NavTripData { id = "B820", tiles = Plan, label = "A", goalTile = "A", goalX = 300,
                    joins = Plan.Zip(Plan.Skip(1), (a, b) => new NavTripJoin { from = a, to = b, side = "E" }).ToArray() };
                var trip = new NavTrip(data, _ => (true, 0d, 0d));
                Assert.IsFalse(trip.Failed, trip.FailReason);
                nav.StartTrip(trip, 0, 0, remember: false);
                typeof(NavigationService).GetField("m_TripPlanning", Private).SetValue(nav, false);
                var camera = host.AddComponent<Camera>();
                camera.enabled = false;
                map = FullMapView.Create(nav, camera);


                var path = new RoutePath(8, 8) { Count = 4 };
                for (int i = 0; i < path.Count; i++)
                {
                    path.S[i] = i * 100;
                    path.Points[i] = Vector2.right * path.S[i];
                }
                typeof(NavTrip).GetProperty(nameof(NavTrip.Combined)).SetValue(trip, path);
                map.Open();
                var tracker = new RouteTracker();
                var guidance = new NavGuidance();
                var progress = new string[samples.Length];
                int[] metres = { 0, 50, 100, 200, 200, 300 };
                for (int i = 0; i < samples.Length; i++)
                {
                    trip.SetCurrent(samples[i].ToString());
                    var pos = new Vector2(metres[i], samples[i] == 'X' ? 100 : 0);
                    tracker.Update(path, pos, 90, 10, RouteTracker.RerouteHoldS + 1, ref guidance, trip.Current, Plan.Length - 1);
                    typeof(NavigationService).GetField("m_Guide", Private).SetValue(nav, guidance);
                    typeof(FullMapView).GetMethod("SyncVisits", Private).Invoke(map, null);
                    typeof(FullMapView).GetMethod("RefreshTripProgress", Private).Invoke(map, new object[] { true });
                    progress[i] = ((Text)typeof(FullMapView).GetField("m_Sub", Private).GetValue(map)).text;
                    var rows = map.GetComponentsInChildren<Text>()
                        .Where(t => t.name.StartsWith("Visit") && t.name != "VisitProgress").Select(t => t.text).ToArray();
                    TestContext.WriteLine($"{samples} {pos} {samples[i]} index={trip.Current} {progress[i]} [{string.Join(" | ", rows)}]");
                    Assert.AreEqual(samples[i] != 'X', guidance.OnRoute);
                    Assert.AreEqual(expected[i], trip.Current);
                    Assert.AreEqual(i == samples.Length - 1, guidance.Arrived);
                    StringAssert.StartsWith(guidance.Arrived ? NavText.Arrived : NavText.Remaining, progress[i]);
                    if (samples[i] != 'C') continue;
                    StringAssert.Contains("C", rows.Single(r => r.Contains("teraz")));
                    StringAssert.Contains("A", rows.Last());
                    if (checkSkipped) Assert.IsFalse(rows.Any(r => r.Contains("B")), "Pominięta B nadal widoczna w C");
                }
                return progress;
            }
            finally
            {
                if (map != null) { map.Close(); Object.DestroyImmediate(map.gameObject); }
                Object.DestroyImmediate(host);
                if (previous == null && EventSystem.current != null) Object.DestroyImmediate(EventSystem.current.gameObject);
            }
        }
    }
}
