using System.Collections;
using System.IO;
using Game.Gameplay;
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
