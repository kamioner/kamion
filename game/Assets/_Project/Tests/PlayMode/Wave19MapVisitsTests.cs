using System.IO;
using Game.Controls;
using Game.UI.Layout;
using Game.World.Streaming;
using UnityEngine.UI;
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

        [Test]
        public void MapEnablesGpsBeforeShowingTheRouteOnlyOnce()
        {
            map = FullMapView.Create(nav);
            var trip = nav.Trip;
            int calls = 0;
            nav.WithoutGps = true;
            nav.EnableGps = () =>
            {
                Assert.IsFalse(FullMapView.IsOpen);
                nav.WithoutGps = false;
                calls++;
            };
            map.Open();
            Assert.IsTrue(FullMapView.IsOpen);
            map.Close();
            map.Open();
            Assert.AreEqual(1, calls);
            Assert.AreSame(trip, nav.Trip);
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
            Canvas.ForceUpdateCanvases();
            var rows = Rows();
            Assert.AreEqual(5, rows.Length);
            Assert.AreEqual("4.   Białystok   • teraz", rows.Single(t => t.text.Contains("teraz")).text);
            var list = map.GetComponentInChildren<VisitButton>();
            var background = list.GetComponent<Image>().color;
            foreach (var row in rows)
            {
                Assert.GreaterOrEqual(UiContrast.Ratio(row.color, background), UiContrast.AaText);
                Assert.LessOrEqual(row.preferredWidth, row.rectTransform.rect.width);
            }
            Assert.GreaterOrEqual(UiContrast.Ratio(UiFocus.FocusColor, background), UiContrast.AaLargeOrGraphic);
            var corners = new Vector3[4];
            ((RectTransform)list.transform).GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var px = camera.WorldToScreenPoint(corner);
                Assert.That(px.x, Is.InRange((width - 1920) / 2f, (width + 1920) / 2f));
                Assert.That(px.y, Is.InRange(0f, 1080f));
            }
        }

        Text[] Rows() => map.GetComponentsInChildren<Text>()
            .Where(t => t.name.StartsWith("Visit") && t.name != "VisitProgress").ToArray();

        [Test]
        public void PadScrollAndCollapseDoNotDriveAndCloseRestoresSelection()
        {
            map = FullMapView.Create(nav);
            var events = EventSystem.current;
            var old = events.currentSelectedGameObject;
            events.SetSelectedGameObject(host);
            try
            {
                map.Open();
                var cursor = new LapCursor(Route);
                foreach (var id in Route.Take(4)) Assert.IsTrue(cursor.TryEnter(id));
                map.SetVisits(Route, cursor.VisitIndex);
                var button = map.GetComponentInChildren<VisitButton>();
                Assert.AreSame(button.gameObject, events.currentSelectedGameObject);
                Assert.IsTrue(UiFocus.IsTop(map));
                string first = Rows().First().text;
                var move = new AxisEventData(events) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
                ExecuteEvents.Execute(events.currentSelectedGameObject, move, ExecuteEvents.moveHandler);
                Assert.IsTrue(move.used);
                Assert.AreNotEqual(first, Rows().First().text);
                Assert.AreEqual(3, cursor.VisitIndex);
                Assert.AreEqual(Route[4], cursor.NextTileId);
                Assert.AreEqual(3, nav.Trip.Current);
                button.onClick.Invoke();
                Assert.IsTrue(map.VisitsCollapsed);
                Assert.IsEmpty(Rows());
                map.Close();
                Assert.AreSame(host, events.currentSelectedGameObject);
                Assert.IsFalse(UiFocus.IsTop(map));
                map.Open();
                Assert.IsTrue(map.VisitsCollapsed);
                map.SetVisitsCollapsed(false);
                Assert.IsNotEmpty(Rows());
            }
            finally
            {
                map.Close();
                events.SetSelectedGameObject(old);
            }
        }

        [Test]
        public void TurnAroundGroupsBeforeResolvingNamesAndKeepsDestination()
        {
            map = FullMapView.Create(nav);
            map.Open();
            var pin = nav.Pin;
            var trip = nav.Trip;
            string[] segments = { "A", "A", "B", "A", null, "A", "C" };
            string Name(string id) => id == "C" ? "Cel" : "Łąki";
            map.SetVisits(segments, 2, Name);
            Assert.AreEqual("3.   Łąki   • teraz", Rows().Single(r => r.text.Contains("teraz")).text);
            Assert.AreEqual("5.   Cel", Rows().Last().text);
            map.SetVisits(segments.Reverse(), 1, Name);
            CollectionAssert.AreEqual(new[] { "1.   Cel", "2.   Łąki   • teraz", "3.   Łąki", "4.   Łąki", "5.   Łąki" },
                Rows().Select(t => t.text));
            Assert.AreSame(trip, nav.Trip);
            Assert.IsTrue(nav.HasPin);
            Assert.AreEqual(pin, nav.Pin);
            map.SetVisits(Route, -1);
            Assert.IsFalse(Rows().Any(r => r.text.Contains("teraz")));
            map.SetVisits(null, 0);
            Assert.IsEmpty(Rows());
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
