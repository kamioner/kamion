using System.Linq;
using Game.Core.Navigation;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Tests
{
    public class ActiveCargoMapTests
    {
        const string Region = "bialystok-kleeberga";
        const string SavedPin = "nav.dest." + Region;

        // WORKING_VALUE: synthetic straight road and pickup, independent of the job catalog.
        static RouteGraph Road()
        {
            var nodes = new[] { Vector2.zero, Vector2.right * 1000, Vector2.right * 2000 };
            var graph = new RouteGraph
            {
                NodePos = nodes, NodeFlags = new byte[3],
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 },
                EdgeLength = new[] { 1000f, 1000f }, EdgeClass = new byte[2],
                EdgeFlags = new byte[2], EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 40, 40 }, EdgeMaxSpeedOsm = new[] { true, true },
                EdgeStart = new[] { 0, 2, 4 }, Names = new[] { "" },
                Points = new[] { nodes[0], nodes[1], nodes[1], nodes[2] }
            };
            graph.BuildAdjacency();
            return graph;
        }

        static void Capture(FullMapView map, Camera camera, string file)
        {
            if (camera == null) return;
            map.DrawNow();
            Canvas.ForceUpdateCanvases();
            var old = RenderTexture.active;
            var target = camera.targetTexture;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                System.IO.File.WriteAllBytes(file, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                Object.DestroyImmediate(image);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReopenOutsidePickup(bool ordinary)
        {
            var events = Object.FindAnyObjectByType<EventSystem>();
            var host = new GameObject("ActiveCargoMap");
            var saved = PlayerPrefs.HasKey(SavedPin) ? PlayerPrefs.GetString(SavedPin) : null;
            FullMapView map = null;
            Camera camera = null;
            RenderTexture target = null;
            string dir = System.Environment.GetEnvironmentVariable("KAMION_B155_SHOTS");
            try
            {
                var nav = NavigationService.Install(host, host.transform, null, host.transform, Region);
                var road = Road();
                nav.SetGraphForTest(road);
                nav.SetPoseForTest(Vector2.right * 25, 90, 0);
                var data = new NavTripData { id = "cargo", label = "Dostawa", tiles = new[] { Region },
                    goalTile = Region, goalX = 1975 };
                var cargo = new NavTrip(data, _ => (true, 0d, 0d), strict: true);
                cargo.Legs[0].Graph = road;
                nav.StartTrip(cargo, 0, 0, remember: false);
                nav.StepTripForTest();
                Assert.IsTrue(nav.Path.HasRoute);
                var ordinaryId = NavTripsData.LoadDefault().trips[0].id;
                string request = "none";
                nav.RequestTrip = id => request = id;
                nav.RefreshTripChoices = () => nav.TripIds = nav.Position.x <= 75
                    ? new[] { "cargo" } : ordinary ? new[] { ordinaryId } : System.Array.Empty<string>();
                if (!string.IsNullOrEmpty(dir))
                {
                    camera = host.AddComponent<Camera>();
                    camera.enabled = false;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    target = RenderTexture.GetTemporary(1920, 1080, 24);
                    camera.targetTexture = target;
                }
                map = FullMapView.Create(nav, camera);
                map.Open();
                CollectionAssert.Contains(nav.TripIds, cargo.Id);
                map.Close();

                nav.StepForTest(Vector2.right * 740, 90, 0, RouteTracker.EtaPeriodS);
                map.Open();
                CollectionAssert.DoesNotContain(nav.TripIds, cargo.Id);
                var trip = map.GetComponentsInChildren<Button>(true).Single(b => b.name == "Trip");
                var sub = map.GetComponentsInChildren<Text>().Single(t => t.name == "Sub");
                Capture(map, camera, dir + (ordinary ? "/ordinary.png" : "/empty.png"));
                Assert.IsTrue(trip.gameObject.activeInHierarchy);
                Assert.IsFalse(trip.interactable);
                StringAssert.Contains(data.label, trip.GetComponentInChildren<Text>().text);
                trip.onClick.Invoke();
                Assert.AreEqual("none", request);
                Assert.AreSame(cargo, nav.Trip);
                var first = sub.text;
                nav.StepForTest(Vector2.right * 1250, 90, 0, RouteTracker.EtaPeriodS);
                map.SendMessage("LateUpdate");
                TestContext.WriteLine($"cargo -> [{string.Join(",", nav.TripIds)}] -> {nav.Trip.Id}: {first} -> {sub.text}");
                StringAssert.Contains("2 min", first);
                StringAssert.Contains("1 min", sub.text);
                Assert.AreNotEqual(first.Split('·')[0], sub.text.Split('·')[0]);

                var clear = map.GetComponentsInChildren<Button>(true).Single(b => b.name == "Secondary");
                Assert.IsFalse(clear.gameObject.activeInHierarchy);
                clear.onClick.Invoke();
                Assert.AreSame(cargo, nav.Trip);
                nav.EndTrip(false);
                Assert.IsNull(nav.Trip);
                Assert.IsFalse(nav.HasPin);
                map.SendMessage("LateUpdate");
                Assert.AreEqual(ordinary, trip.gameObject.activeInHierarchy);
                if (ordinary)
                {
                    Assert.IsTrue(trip.interactable);
                    trip.onClick.Invoke();
                    Assert.AreEqual(ordinaryId, request);
                }
            }
            finally
            {
                if (map != null) { map.Close(); Object.DestroyImmediate(map.gameObject); }
                Object.DestroyImmediate(host);
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (events == null && Object.FindAnyObjectByType<EventSystem>() is EventSystem added)
                    Object.DestroyImmediate(added.gameObject);
                if (saved != null) PlayerPrefs.SetString(SavedPin, saved);
            }
        }
    }
}
