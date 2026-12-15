using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.UI.Skins;
using Game.UI.Skins.M07;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM07
    {
        GameObject source;
        string original;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            source = new GameObject("M07 service fixtures");
            source.SetActive(false);
            source.AddComponent<Game.Cameras.CameraRig>().mode = Game.Cameras.CameraMode.Chase;
            var nav = source.AddComponent<Game.UI.Navigation.NavigationService>();
            nav.TripIds = new[] { "demo" };
            nav.TripLabels = new[] { "Odbiór ładunku w Białymstoku" };
        }

        [TearDown]
        public void Cleanup()
        {
            SkinCatalog.Select(original, false);
            Object.DestroyImmediate(source);
        }

        // WORKING_VALUE: synthetic preview inputs, no save or trip requests.
        DriverModel Sample(DriverPage page)
        {
            var m = new DriverModel(page) { Primary = () => {}, Secondary = () => {} };
            switch (page)
            {
                case DriverPage.Mail:
                    m.Mail(source.GetComponent<Game.UI.Navigation.NavigationService>(), "demo", "Dyspozytornia");
                    break;
                case DriverPage.Radio: m.Radio("60%", false); break;
                case DriverPage.Photos: m.Photos(source.GetComponent<Game.Cameras.CameraRig>(), "W trasie", false); break;
                case DriverPage.Extended:
                    m.Drive(new CabDisplayState { EngineRpm = 1200, BrakeCruiseKmh = 70,
                        RetarderLever = 2, FuelLitres = 328, DrivingMinutes = 83 }, null);
                    break;
            }
            return m;
        }

        [UnityTest]
        public IEnumerator ActionsAndFocus()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            var go = new GameObject("M07");
            try
            {
                var document = go.AddComponent<UIDocument>();
                document.panelSettings = settings;
                var root = document.rootVisualElement;
                var opener = new Button();
                root.Add(opener);
                yield return null;
                Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M07/rozszerzony"));
                foreach (DriverPage page in System.Enum.GetValues(typeof(DriverPage)))
                {
                    SkinCatalog.Select("dysp", false);
                    opener.Focus();
                    using (new DriverPanel(root, new DriverModel(page), null))
                    {
                        var empty = root.Q(className: "m07");
                        foreach (var label in empty.Query<Label>(className: "value").ToList())
                            Assert.AreEqual("—", label.text);
                        foreach (var button in empty.Query<Button>().ToList())
                            if (button.name != "back") Assert.IsFalse(button.enabledSelf);
                    }
                    int a = 0, b = 0, closed = 0;
                    var m = Sample(page);
                    m.Primary = () => { a++; if (page == DriverPage.Photos) m.HudHidden = true; };
                    m.Secondary = () => { b++; if (page == DriverPage.Radio) m.Radio(null, true); };
                    using (new DriverPanel(root, m, () => closed++))
                    {
                        yield return null;
                        var view = root.Q(className: "m07");
                        var buttons = view.Query<Button>().ToList();
                        var value = view.Q<Label>(className: "value").text;
                        Assert.AreNotEqual("—", value);
                        Submit(buttons[0]);
                        buttons[1].Focus();
                        yield return null;
                        SkinCatalog.Select("list", false);
                        yield return null;
                        var second = root.Q<Button>(buttons[1].name);
                        Assert.AreSame(second, root.panel.focusController.focusedElement);
                        Assert.AreEqual(value, root.Q<Label>(className: "value").text);
                        if (page == DriverPage.Photos) Assert.AreEqual("Pokaż HUD", root.Q<Button>("action-ukryj-hud").text);
                        Submit(second);
                        yield return null;
                        Assert.AreEqual(1, a);
                        Assert.AreEqual(1, b);
                        if (page == DriverPage.Radio) Assert.AreEqual("Włącz dźwięk", second.text);
                        if (page != DriverPage.Extended)
                        {
                            Submit(root.Q<Button>("back"));
                            yield return null;
                            Assert.AreEqual(1, closed);
                        }
                    }
                    yield return null;
                    Assert.AreSame(opener, root.panel.focusController.focusedElement);
                }
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(settings);
            }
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

                var model = new DriverModel(DriverPage.Extended);
                using var panel = new DriverPanel(new VisualElement(), model, null);
                var cab = new CabDisplaySource();
                var state = new CabDisplayState();
                double time = 0;
                System.Action sample = () =>
                {
                    cab.Sample(truck.Model, trailer.Model, truck.Coupled, null, truck.transform, null, time, ref state);
                    model.Drive(state, truck.Model.Group);
                    panel.Refresh();
                };
                int samples = 0;
                Assert.Greater(GcAllocCounter.Count(() => System.GC.KeepAlive(new byte[64])), 0);
                for (int step = 0; step < 600; step++)
                {
                    truck.Input.Throttle = Mathf.Clamp01((30f - (float)truck.SpeedKmh) * 0.15f);
                    truck.Tick(dt);
                    Physics.Simulate(dt);
                    time += dt;
                    if (step < 100) sample();
                    else samples += GcAllocCounter.Count(sample);
                }
                Debug.Log($"[M07] 500 samples GC.Alloc={samples} km/h={state.SpeedKmh}");
                Assert.IsTrue(truck.Coupled);
                Assert.Greater(state.SpeedKmh, 0);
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
        public IEnumerator HighOverlays()
        {
            var dir = System.Environment.GetEnvironmentVariable("KAMION_M07_CAPTURE");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("KAMION_M07_CAPTURE");
            string original = SkinCatalog.Current.Info.id;
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            var go = new GameObject("M07 capture");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            var scene = new Texture2D(2, 2);
            var frame = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var target = RenderTexture.GetTemporary(frame.width, frame.height, 24);
            settings.targetTexture = target;
            document.panelSettings = settings;
            try
            {
                go.SetActive(true);
                var root = document.rootVisualElement;
                root.style.flexGrow = 1;
                foreach (string weather in new[] { "clear", "overcast" })
                {
                    Assert.IsTrue(scene.LoadImage(File.ReadAllBytes(Path.Combine(dir, weather, "chase-hud.png"))));
                    Assert.AreEqual(frame.width, scene.width);
                    Assert.AreEqual(frame.height, scene.height);
                    root.style.backgroundImage = scene;
                    foreach (string id in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(id, false);
                        foreach (DriverPage page in System.Enum.GetValues(typeof(DriverPage)))
                        {
                            var m = Sample(page);
                            using var panel = new DriverPanel(root, m, null);
                            for (int i = 0; i < 12; i++) yield return null;
                            Assert.Greater(root.Q<Button>().worldBound.width, 0);
                            var previous = RenderTexture.active;
                            try
                            {
                                RenderTexture.active = target;
                                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                                frame.Apply();
                            }
                            finally { RenderTexture.active = previous; }
                            File.WriteAllBytes(Path.Combine(dir, $"{weather}-{id}-{m.Page}.png"), frame.EncodeToPNG());
                        }
                    }
                }
            }
            finally
            {
                SkinCatalog.Select(original, false);
                go.SetActive(false);
                settings.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(go);
                Object.Destroy(settings);
                Object.Destroy(frame);
                Object.Destroy(scene);
            }
        }
        static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

    }
}
