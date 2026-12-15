using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI.Navigation;
using Game.UI.Skins;
using Game.UI.Skins.M10;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM10
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M10Binder panel;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M10");
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = settings;
            root = document.rootVisualElement;
        }

        [TearDown]
        public void Teardown()
        {
            panel?.Dispose();
            SkinCatalog.Select(original, false);
            Object.Destroy(owner);
            Object.Destroy(settings);
        }

        static readonly string[] Pages = { "panel-techniczny", "przyjecie", "dojazd", "sprzeg" };

        void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            var button = root.Q<Button>(name);
            evt.target = button;
            button.SendEvent(evt);
        }

        [Test]
        public void MissingListUsesBase()
        {
            SkinCatalog.Select("list", false);
            foreach (string page in Pages)
            {
                bool missing = false;
                var view = M10Contract.Create(SkinCatalog.Current, page, path =>
                {
                    if (path.StartsWith("Skins/list/")) { missing = true; return null; }
                    return Resources.Load<VisualTreeAsset>(path);
                });
                Assert.IsTrue(missing);
                Assert.IsNotNull(view.Q<Button>(M10Contract.Names(page).run));
            }
        }

        [UnityTest]
        public IEnumerator ActionsFocusAndSwitch()
        {
            var opener = new Button();
            root.Add(opener);
            foreach (var page in Pages)
            {
                SkinCatalog.Select("dysp", false);
                int runs = 0, checks = 0, closed = 0;
                var n = M10Contract.Names(page);
                var model = new M10Model(page);
                panel = new M10Binder(root, model, () => closed++, opener);
                yield return null;
                Assert.IsFalse(root.Q<Button>(n.run).enabledSelf);
                Assert.AreEqual("Brak danych", root.Q<Label>("status").text);
                model.Update("A", "B", () => runs++, () => checks++);
                root.Q<Button>(n.run).Focus();
                yield return null;
                SkinCatalog.Select("list", false);
                yield return null;
                Assert.AreSame(root.Q<Button>(n.run), root.panel.focusController.focusedElement);
                Assert.AreEqual("A", root.Q<Label>(n.first).text);
                Submit(n.run);
                Assert.AreEqual(1, runs);
                if (page == "sprzeg")
                {
                    Submit(n.other);
                    Assert.AreEqual(1, checks);
                }
                if (page == "przyjecie")
                {
                    SkinCatalog.Select("dysp", false);
                    Assert.IsFalse(root.Q<Button>(n.run).enabledSelf);
                    model.Run();
                    Assert.AreEqual(1, runs);
                    model.ReservationRejected("Odmowa");
                    Assert.IsTrue(root.Q<Button>(n.run).enabledSelf);
                }
                Submit(page == "przyjecie" ? n.other : "back");
                yield return null;
                Assert.AreEqual(1, closed);
                Assert.AreSame(opener, root.panel.focusController.focusedElement);
            }
        }

        [Test]
        public void ExpiredOfferAndArrival()
        {
            var nav = owner.AddComponent<NavigationService>();
            nav.TripIds = new[] { "job" };
            nav.TripLabels = new[] { "Ładunek" };
            int requests = 0;
            nav.RequestTrip = _ => requests++;
            var model = new M10Model("przyjecie");
            model.Offer(nav, "job", "Plac");
            nav.TripIds = System.Array.Empty<string>();
            model.Run();
            Assert.AreEqual(0, requests);
            Assert.AreEqual("Oferta niedostępna", model.Notice);
            var arrival = new M10Model("dojazd");
            arrival.Approach("Brama", YardGuidance.Evaluate(1, 0, "A"), () => requests++);
            Assert.IsFalse(arrival.CanRun);
            Assert.AreEqual("A", arrival.Second);
        }

        [Test]
        public void MovingRigSampling()
        {
            const float dt = 0.01f;
            var previous = Physics.simulationMode;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);

            VehicleBody truck = null;
            TrailerBody trailer = null;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var origin = Vector3.down * 600f;
                ground.transform.position = origin + Vector3.down * 0.5f;
                ground.transform.localScale = new Vector3(900, 1, 900);
                ground.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
                Physics.SyncTransforms();
                var data = VehicleDataAsset.LoadDefault();
                var mats = GrayboxMaterials.CreateRuntime();
                truck = GrayboxTractorBuilder.Build(data, null, mats);
                trailer = GrayboxTrailerBuilder.Build(data, null, mats);
                truck.ResetPose(origin, Quaternion.identity);
                trailer.Initialize(truck.Data, CargoPreset.Gross40t, truck.Model.MassProps.Mass);
                truck.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(truck.Model, origin, Quaternion.identity, out var p, out var q);
                truck.SetPose(p, q);
                CombinationPlacement.Coupled(truck.Model, p, q, trailer.Model, 0f, out var tp, out var tq);
                trailer.SetPose(tp, tq);
                truck.Model.InitParking(false);
                truck.Input = new DriverInput { Selector = GearSelector.Drive };
                truck.SetMoving(30f / 3.6f, 0);
                Physics.SyncTransforms();

                var model = new M10Model("sprzeg");
                System.Action sample = () => model.Observe(truck, null, null);
                int samples = 0;
                Assert.Greater(GcAllocCounter.Count(() => System.GC.KeepAlive(new byte[64])), 0);
                for (int step = 0; step < 600; step++)
                {
                    truck.Input.Throttle = Mathf.Clamp01((30f - (float)truck.SpeedKmh) * 0.15f);
                    truck.Tick(dt);
                    Physics.Simulate(dt);
                    if (step < 100) sample();
                    else samples += GcAllocCounter.Count(sample);
                }
                Debug.Log($"[M10] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
                Assert.IsTrue(truck.Coupled);
                Assert.Greater(truck.SpeedKmh, 0);
                Assert.AreEqual(0, samples);
            }
            finally
            {
                Physics.simulationMode = previous;
                if (truck != null) Object.DestroyImmediate(truck.gameObject);
                if (trailer != null) Object.DestroyImmediate(trailer.gameObject);
                Object.DestroyImmediate(ground);
            }
        }
        [UnityTest]
        public IEnumerator CaptureLayers()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M10_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            string scenes = System.Environment.GetEnvironmentVariable("KAMION_M10_SCENES");
            var scene = new Texture2D(2, 2);
            // WORKING_VALUE: visual fixtures, never used in a running job.
            try
            {
                foreach (var weather in string.IsNullOrEmpty(scenes) ? new[] { "" } : new[] { "clear", "overcast" })
                {
                    if (weather.Length > 0)
                    {
                        var path = Path.Combine(scenes, "po-" + weather, "chase-hud.png");
                        Assert.IsTrue(scene.LoadImage(File.ReadAllBytes(path)));
                        root.style.backgroundImage = scene;
                    }
                    foreach (var id in new[] { "dysp", "list" })
                    foreach (var page in Pages)
                    {
                        SkinCatalog.Select(id, false);
                        panel?.Dispose();
                        var data = new M10Model(page);
                        switch (page)
                        {
                            case "panel-techniczny": data.Update("60 kl./s", "Plac prób", () => { }); break;
                            case "przyjecie": data.Update("Firanka · ładunek suchy", "Białystok", () => { }); break;
                            case "dojazd": data.Approach("Brama północna", YardGuidance.Evaluate(1, -1, "B"), () => { }); break;
                            case "sprzeg": data.Update("N-24", "Otwarty", () => { }, () => { }); break;
                        }
                        panel = new M10Binder(root, data, null);
                        var old = RenderTexture.active;
                        RenderTexture.active = layer;
                        GL.Clear(true, true, Color.clear);
                        RenderTexture.active = old;
                        for (int i = 0; i < 10; i++) yield return null;
                        var image = new Texture2D(layer.width, layer.height, TextureFormat.RGBA32, false);
                        old = RenderTexture.active;
                        RenderTexture.active = layer;
                        image.ReadPixels(new Rect(0, 0, layer.width, layer.height), 0, 0);
                        RenderTexture.active = old;
                        image.Apply();
                        var prefix = weather.Length > 0 ? weather + "-" : "";
                        File.WriteAllBytes(Path.Combine(dir, prefix + id + "-" + page + ".png"), image.EncodeToPNG());
                        Object.Destroy(image);
                    }
                }
            }
            finally
            {
                Object.Destroy(scene);
                settings.targetTexture = null;
                RenderTexture.ReleaseTemporary(layer);
            }
        }
    }
}
