using System.IO;
using System.Linq;
using System.Reflection;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic route, anchors, display sizes and destination.
    public class Wave19MapVisitsTests
    {
        static readonly string[] Route = { "Białystok", "Jeżewo", "Tykocin", "Białystok", "Wasilków", "Supraśl", "Krynki", "Sokółka" };
        GameObject host;
        NavigationService nav;
        FullMapView map;
        EventSystem previous;
        RenderTexture target;

        [SetUp]
        public void SetUp()
        {
            previous = EventSystem.current;
            host = new GameObject("MapVisits");
            nav = host.AddComponent<NavigationService>();
            nav.regionId = Route[0];
            var graph = new RouteGraph { NodePos = new[] { Vector2.zero }, NodeFlags = new byte[1],
                Names = new[] { "" }, EdgeStart = new[] { 0 } };
            graph.BuildAdjacency();
            nav.SetGraphForTest(graph);
            typeof(NavigationService).GetField("m_Map", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(nav, new NavMapData { Names = graph.Names });
            var data = new NavTripData { id = "loop", label = Route.Last(), tiles = Route,
                goalTile = Route.Last(), goalX = 220, goalY = 160,
                joins = Route.Zip(Route.Skip(1), (a, b) => new NavTripJoin { from = a, to = b, side = "E" }).ToArray() };
            nav.StartTrip(new NavTrip(data, _ => (true, 0d, 0d)), 0, 0, remember: false);
            foreach (string id in Route.Skip(1).Take(3)) nav.Trip.SetCurrent(id);
            Assert.AreEqual(3, nav.Trip.Current);
        }

        [TearDown]
        public void TearDown()
        {
            if (map != null) { map.Close(); Object.DestroyImmediate(map.gameObject); }
            Object.DestroyImmediate(host);
            if (target != null) RenderTexture.ReleaseTemporary(target);
            if (previous == null && EventSystem.current != null) Object.DestroyImmediate(EventSystem.current.gameObject);
        }

        [TestCase(1920)]
        [TestCase(3840)]
        public void MapAtSecondVisit(int width)
        {
            var camera = host.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            target = RenderTexture.GetTemporary(width, 1080, 24);
            camera.targetTexture = target;
            map = FullMapView.Create(nav, camera);
            map.Open();
            Assert.IsTrue(FullMapView.IsOpen);
            string dir = System.Environment.GetEnvironmentVariable("KAMION_B437_SHOTS");
            if (!string.IsNullOrEmpty(dir)) Capture(map, camera, Path.Combine(dir, $"map-{width}.png"));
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

    }
}
