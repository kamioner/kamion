using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.UI.Skins;
using Game.UI.Skins.M06;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM06
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        TruckPanel panel;
        int closed;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M06");
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = settings;
            root = document.rootVisualElement;
            closed = 0;
        }

        [TearDown]
        public void Teardown()
        {
            panel?.Dispose();
            SkinCatalog.Select(original, false);
            Object.Destroy(owner);
            Object.Destroy(settings);
        }

        void Open(TruckModel data, TruckPage page)
        {
            panel?.Dispose();
            panel = new TruckPanel(root, data, page, () => closed++);
        }

        void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            var button = root.Q<Button>(name);
            evt.target = button;
            button.SendEvent(evt);
        }

        static CombinationModel Rig()
        {
            var asset = VehicleDataAsset.LoadDefault();
            return new CombinationModel(asset.CreateModel(), asset.CreateTrailer(), true);
        }

        static TruckModel Sample()
        {
            var rig = Rig();
            var state = new CabDisplayState();
            new CabDisplaySource().Sample(rig.Tractor, rig.Trailer, rig.Coupled, null, null, null, 0, ref state);
            var data = new TruckModel();
            data.Sample(state, rig);
            return data;
        }

        [Test]
        public void EmptyAndInheritedTemplates()
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                foreach (TruckPage page in System.Enum.GetValues(typeof(TruckPage)))
                {
                    Open(new TruckModel(), page);
                    Assert.IsFalse(string.IsNullOrEmpty(root.Q<Label>(className: "value").text));
                    Assert.AreEqual(page == TruckPage.Tractor, root.Q<Button>(className: "selected").enabledSelf);
                }
            }
            Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M06/manifest"));
        }

        [UnityTest]
        public IEnumerator ServiceReturnsFocusAndConfirmsOnce()
        {
            decimal paid = 0;
            var data = new TruckModel { Faults = "ABS", RepairPln = 12m, Repair = cost => paid += cost };
            Open(data, TruckPage.Tractor);
            yield return null;
            Submit("action-wybierz-serwis");
            Assert.AreEqual(TruckPage.Service, panel.Page);
            SkinCatalog.Select("list", false);
            Submit("back");
            yield return null;
            Assert.AreSame(root.Q<Button>("action-wybierz-serwis"), root.panel.focusController.focusedElement);
            Submit("action-wybierz-serwis");
            Submit("action-zatwierdz");
            Assert.AreEqual(12m, paid);
            Assert.IsFalse(data.ConfirmRepair());
            Assert.AreEqual(1, closed);
        }

        [UnityTest]
        public IEnumerator PurchaseOrInterrupt()
        {
            var data = new TruckModel();
            var state = new CabDisplayState { FuelLitres = 90, FuelCapacityLitres = 100 };
            data.Sample(state, null);
            int cancelled = 0;
            decimal paid = 0;
            data.Purchase = (litres, cost) => { Assert.AreEqual(10, litres); paid += cost; };
            data.Interrupt = () => cancelled++;
            data.PrepareFuel(20, null, FuelQuote.Calculate);
            Assert.IsFalse(data.CanBuy);
            data.PrepareFuel(20, 6m, FuelQuote.Calculate);
            Open(data, TruckPage.Fuel);
            yield return null;
            SkinCatalog.Select("list", false);
            Assert.AreEqual("10,0 l", root.Q<Label>("data-litry").text);
            Submit("action-przerwij");
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0m, paid);
            Assert.IsFalse(data.CanBuy);
            data.PrepareFuel(20, 6m, FuelQuote.Calculate);
            Open(data, TruckPage.Fuel);
            Submit("action-tankuj");
            Assert.AreEqual(60m, paid);
            Assert.IsFalse(data.FinishFuel(true));
            Assert.AreEqual(2, closed);
        }

        [UnityTest]
        public IEnumerator AxlesSurviveSwitch()
        {
            Open(Sample(), TruckPage.Manifest);
            yield return null;
            Submit("action-obejrzyj-rozklad");
            var loads = root.Q<Label>("data-osie").text;
            StringAssert.Contains("kN", loads);
            SkinCatalog.Select("list", false);
            Assert.AreEqual(loads, root.Q<Label>("data-osie").text);
        }

        [Test]
        public void DrivingSampleAfterWarmup()
        {
            var model = Sample();
            var state = model.Cab.Value;
            System.Action drive = () =>
            {
                for (int i = 0; i < 500; i++)
                {
                    state.SpeedKmh = i % 90;
                    state.FuelLitres -= 0.001f;
                    model.Sample(state, model.Rig);
                }
            };
            GcAllocCounter.AssertZero(drive, drive);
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

                var model = new TruckModel();
                var cab = new CabDisplaySource();
                var state = new CabDisplayState();
                double time = 0;
                System.Action sample = () =>
                {
                    cab.Sample(truck.Model, trailer.Model, truck.Coupled, null, truck.transform, null, time, ref state);
                    model.Sample(state, truck.Combination);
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
                Debug.Log($"[M06] 500 samples GC.Alloc={samples} km/h={state.SpeedKmh}");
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
        public IEnumerator CaptureLayers()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M06_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            var data = Sample();
            // WORKING_VALUE fixtures for visual QA only.
            data.Faults = "ABS naczepy";
            data.RepairPln = 120m;
            data.Repair = _ => { };
            data.Purchase = (_, _) => { };
            data.PrepareFuel(100, 6.25m, FuelQuote.Calculate);
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (TruckPage page in System.Enum.GetValues(typeof(TruckPage)))
                {
                    SkinCatalog.Select(id, false);
                    Open(data, page);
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
                    File.WriteAllBytes(Path.Combine(dir, id + "-" + page + ".png"), image.EncodeToPNG());
                    Object.Destroy(image);
                }
            }
            finally
            {
                settings.targetTexture = null;
                RenderTexture.ReleaseTemporary(layer);
            }
        }
    }
}

