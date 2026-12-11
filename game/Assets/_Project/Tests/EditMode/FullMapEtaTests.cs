using System;
using System.IO;
using System.Reflection;
using Game.Core.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class FullMapEtaTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject m_Host;
        Component m_AddedEvents;
        Component m_Nav, m_Map, m_Sub;
        RoutePath m_Path;

        [SetUp]
        public void SetUp()
        {
            // Game.UI is not a direct dependency of the EditMode assembly.
            Type navType = Type.GetType("Game.UI.Navigation.NavigationService, Game.UI", true);
            Type tripType = Type.GetType("Game.UI.Navigation.NavTrip, Game.UI", true);
            Type dataType = Type.GetType("Game.UI.Navigation.NavTripData, Game.UI", true);
            Type eventType = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI", true);
            var existingEvents = Object.FindAnyObjectByType(eventType);
            m_Host = new GameObject("FullMapEtaTest");
            m_Nav = m_Host.AddComponent(navType);
            object data = Activator.CreateInstance(dataType);
            SetField(data, "id", "eta-test");
            Func<string, (bool, double, double)> anchor = _ => (true, 0d, 0d);
            SetField(m_Nav, "m_Trip", Activator.CreateInstance(tripType, data, anchor, false));

            m_Path = new RoutePath(2, 1);
            m_Path.Add(Vector2.zero, 0, 40);
            m_Path.Add(new Vector2(0, 2000), 0, 40);
            SetField(m_Nav, "m_Path", m_Path);
            SetPin("HasPin", true);
            SetPin("Pin", m_Path.Points[1]);
            SetPin("PinOnRoad", m_Path.Points[1]);
            CreateMap();
            if (existingEvents == null) m_AddedEvents = (Component)Object.FindAnyObjectByType(eventType);
            Invoke(m_Map, "SetVisible", true);
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Map != null)
            {
                Invoke(m_Map, "Close");
                Object.DestroyImmediate(m_Map.gameObject);
            }
            if (m_Host != null) Object.DestroyImmediate(m_Host);
            if (m_AddedEvents != null)
                Object.DestroyImmediate(m_AddedEvents.gameObject);
        }

        [Test]
        public void OpenMapShowsProgressWithSamePathAndPin()
        {
            Sample(740f);
            string first = Subtitle;
            Sample(1080f);
            string second = Subtitle;

            TestContext.WriteLine($"740 m -> {first} | 1080 m -> {second}; pin=(0, 2000), path version={m_Path.Version}");
            Assert.That(first, Is.EqualTo("pozostało 1,3 km · ok. 2 min"));
            Assert.That(second, Is.EqualTo("pozostało 920 m · ok. 1 min"));
        }

        [Test]
        public void DenseSamplesWithSameVisibleValuesLeaveSubtitleUntouched()
        {
            Sample(740f);
            Assert.That(Subtitle, Is.EqualTo("pozostało 1,3 km · ok. 2 min"));
            const string marker = "Check for subtitle writes";
            Subtitle = marker;

            for (int i = 1; i <= 20; i++) Sample(740f + i * 0.1f);
            Assert.That(Subtitle, Is.EqualTo(marker));

            // ETA can change on its own (e.g. after the tracker finishes recalculating it).
            SetGuidance(1258f, 60f);
            Assert.That(Subtitle, Is.EqualTo("pozostało 1,3 km · ok. 1 min"));
        }

        [Test]
        public void LosingEtaClearsPreviousMinutesWithPathAndPinIntact()
        {
            Sample(740f);
            Assert.That(Subtitle, Does.EndWith("ok. 2 min"));

            SetGuidance(1260f, 0f);
            Assert.That(Subtitle, Is.EqualTo("pozostało 1,3 km"));

            SetField(m_Nav, "m_Guide", default(NavGuidance));
            Invoke(m_Map, "LateUpdate");
            Assert.That(Subtitle, Is.Empty);
        }

        [Test]
        public void ArrivalWaitsForPlanningAndCancellingClearsSubtitle()
        {
            SetField(m_Nav, "m_TripPlanning", true);
            Sample(2000f);
            Assert.That(Subtitle, Is.EqualTo("pozostało 0 m · Wyznaczanie trasy…"));

            SetField(m_Nav, "m_TripPlanning", false);
            object trip = m_Nav.GetType().GetProperty("Trip").GetValue(m_Nav);
            PropertyInfo failed = trip.GetType().GetProperty("Failed");
            failed.SetValue(trip, true);
            Invoke(m_Map, "LateUpdate");
            Assert.That(Subtitle, Is.EqualTo("pozostało 0 m"), "A partial route does not reach the destination");

            failed.SetValue(trip, false);
            Invoke(m_Map, "LateUpdate");
            Assert.That(Subtitle, Is.EqualTo("Cel osiągnięty"));

            Invoke(m_Nav, "EndTrip", false);
            Invoke(m_Map, "LateUpdate");
            Assert.That(Subtitle, Is.Empty);
        }

        [Test, Explicit("Corridor map PNGs from navigation resources, run on demand with graphics")]
        public void CaptureCorridorAtFixedZoom()
        {
            const string region = "bialystok-kleeberga";
            var graph = TileGraph.LoadDefault();
            var origin = graph.Tiles[graph.IndexOf(region)];
            var catalogType = Type.GetType("Game.UI.Navigation.NavTripsData, Game.UI", true);
            var catalog = catalogType.GetMethod("LoadDefault").Invoke(null, null);
            var data = Invoke(catalog, "Find", "tykocin");
            Type tripType = Type.GetType("Game.UI.Navigation.NavTrip, Game.UI", true);
            Func<string, (bool, double, double)> anchor = id =>
            {
                int i = graph.IndexOf(id);
                return i < 0 ? (false, 0d, 0d) : (true, graph.Tiles[i].anchorX, graph.Tiles[i].anchorY);
            };
            object trip = Activator.CreateInstance(tripType, data, anchor, false);
            var tiles = (string[])data.GetType().GetField("tiles").GetValue(data);
            var joins = (Array)data.GetType().GetField("joins").GetValue(data);
            object entry = joins.GetValue(Array.IndexOf(tiles, region) - 1);
            Type entryType = entry.GetType();
            var start = new Vector2((float)((double)entryType.GetField("x").GetValue(entry) - origin.anchorX),
                (float)((double)entryType.GetField("y").GetValue(entry) - origin.anchorY));
            start += 10f * (Vector2)tripType.GetMethod("SideDir").Invoke(null, new[] { entryType.GetField("side").GetValue(entry) });
            SetField(m_Nav, "regionId", region);
            Invoke(m_Nav, "Init");
            Invoke(m_Nav, "StepForTest", start, 270f, 0f, 0f);
            Invoke(m_Nav, "StartTrip", trip, origin.anchorX, origin.anchorY, false);
            Invoke(m_Nav, "StepTripForTest", 1000);
            var path = (RoutePath)m_Nav.GetType().GetProperty("Path").GetValue(m_Nav);
            const float firstPosition = 100f, secondPosition = 1500f;
            Assert.That(path.Length, Is.GreaterThan(secondPosition));

            var cameraObject = new GameObject("CorridorMapCapture");
            var camera = cameraObject.AddComponent<Camera>();
            var target = new RenderTexture(960, 540, 24);
            camera.targetTexture = target;
            try
            {
                Object.DestroyImmediate(m_Map.gameObject);
                CreateMap(camera);
                StepAlong(path, firstPosition);
                Invoke(m_Map, "Open");
                Invoke(m_Map, "OverrideScreen", new Vector2(960, 540), new Rect(0, 0, 960, 540), 96f);
                Invoke(m_Map, "ZoomBy", 1f / (1.6f * 1.6f));
                float zoom = (float)m_Map.GetType().GetProperty("Zoom").GetValue(m_Map);
                string first = CaptureProgress(camera, path, firstPosition);
                string second = CaptureProgress(camera, path, secondPosition);
                Assert.That(second, Is.Not.EqualTo(first));
                Assert.That(m_Map.GetType().GetProperty("Zoom").GetValue(m_Map), Is.EqualTo(zoom));
                TestContext.WriteLine($"EditMode scene '{cameraObject.scene.name}'; {region} -> tykocin; zoom={zoom}; {DateTimeOffset.Now:O}");
            }
            finally
            {
                if (m_Map != null) Invoke(m_Map, "Close");
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(target);
            }
        }

        string CaptureProgress(Camera camera, RoutePath path, float routeS)
        {
            StepAlong(path, routeS);
            Invoke(m_Map, "LateUpdate");
            Invoke(m_Map, "DrawNow");
            string directory = Environment.GetEnvironmentVariable("KAMION_B231_CAPTURE_DIR");
            TestContext.WriteLine($"s={routeS:F0} m; {Subtitle}");
            if (string.IsNullOrEmpty(directory)) return Subtitle;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var target = camera.targetTexture;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(Path.Combine(directory, $"map-{routeS:F0}m.png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
            }
            return Subtitle;
        }

        void StepAlong(RoutePath path, float routeS)
        {
            int i = Array.FindIndex(path.S, 0, path.Count, s => s >= routeS);
            Vector2 point = Vector2.Lerp(path.Points[i - 1], path.Points[i], Mathf.InverseLerp(path.S[i - 1], path.S[i], routeS));
            Invoke(m_Nav, "StepForTest", point, 270f, 0f, 1f);
        }

        void SetGuidance(float distance, float seconds)
        {
            SetField(m_Nav, "m_Guide", new NavGuidance { HasRoute = true, RemainingM = distance, RemainingSeconds = seconds });
            Invoke(m_Map, "LateUpdate");
        }

        void Sample(float metresFromStart)
        {
            Invoke(m_Nav, "StepForTest", new Vector2(0, metresFromStart), 0f, 0f, 1f);
            Invoke(m_Map, "LateUpdate");
        }

        string Subtitle
        {
            get => (string)m_Sub.GetType().GetProperty("text").GetValue(m_Sub);
            set => m_Sub.GetType().GetProperty("text").SetValue(m_Sub, value);
        }

        void SetPin(string name, object value) => m_Nav.GetType().GetProperty(name).SetValue(m_Nav, value);

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Instance).SetValue(target, value);

        void CreateMap(Camera camera = null)
        {
            Type mapType = Type.GetType("Game.UI.Navigation.FullMapView, Game.UI", true);
            m_Map = (Component)mapType.GetMethod("Create").Invoke(null, new object[] { m_Nav, camera });
            m_Sub = (Component)mapType.GetField("m_Sub", Instance).GetValue(m_Map);
        }

        static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Instance).Invoke(target, args);
    }
}
