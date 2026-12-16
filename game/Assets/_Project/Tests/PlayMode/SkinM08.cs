using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.UI.Skins;
using Game.UI.Skins.M08;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM08
    {
        GameObject host;
        PanelSettings panel;
        RenderTexture layer;
        VisualElement root;
        Model model;
        Binder binder;
        string original;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.targetTexture = layer;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            host = new GameObject("M08");
            host.SetActive(false);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            root = document.rootVisualElement;
            model = new Model();
        }

        [TearDown]
        public void Cleanup()
        {
            binder?.Dispose();
            host.SetActive(false);
            Object.Destroy(host);
            Object.Destroy(panel);
            RenderTexture.ReleaseTemporary(layer);
            SkinCatalog.Select(original, false);
        }

        static readonly Contract[] Pages = { Contract.Cab, Contract.Alerts, Contract.Gps, Contract.Cameras };

        [UnityTest]
        public IEnumerator CommandsAndReturn()
        {
            var origin = new Button();
            root.Add(origin);
            int calls = 0;
            model.SwitchView = () => calls |= 1;
            model.Resolve = () => calls |= 2;
            model.OpenMap = () => calls |= 4;
            model.CycleCamera = () => calls |= 8;
            model.Profile = () => calls |= 16;
            model.ReadVehicle(new CabDisplayState { AirLowWarning = true }, default);
            foreach (var page in Pages)
            {
                SkinCatalog.Select("dysp", false);
                binder = new Binder(root, page, model, origin);
                yield return null;
                string last = null;
                foreach (var b in root.Query<Button>().ToList())
                {
                    if (b == origin) continue;
                    b.Focus();
                    last = b.name;
                    using var evt = NavigationSubmitEvent.GetPooled();
                    evt.target = b;
                    b.SendEvent(evt);
                }
                yield return null;
                SkinCatalog.Select("list", false);
                yield return null;
                yield return null;
                Assert.AreSame(Skin.Require<Button>(root, last), root.panel.focusController.focusedElement);
                if (page == Contract.Alerts)
                {
                    Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M08/ostrzezenia"));
                    Assert.AreEqual(HudTexts.Warning(HudWarning.AirLow), root.Q<Label>("data-cisnienie").text);
                    model.ReadVehicle(new CabDisplayState(), default);
                    binder.Refresh();
                    Assert.IsFalse(root.Q<Button>(last).enabledSelf);
                }
                binder.Dispose();
                yield return null;
                Assert.AreSame(origin, root.panel.focusController.focusedElement);
            }
            Assert.AreEqual(31, calls);
        }

        [Test]
        public void EmptyAndNames()
        {
            foreach (string skin in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(skin, false);
                foreach (var page in Pages)
                {
                    using var empty = new Binder(root, page, model);
                    Assert.AreEqual("Brak danych", root.Q<Label>("status").text);
                    foreach (var b in root.Query<Button>().ToList()) Assert.IsFalse(b.enabledSelf);
                }
            }
        }

        [Test]
        public void WarmDriving()
        {
            binder = new Binder(root, Contract.Cab, model);
            void Drive()
            {
                for (int i = 0; i < 500; i++)
                {
                    model.ReadVehicle(new CabDisplayState { SpeedKmh = i % 90 }, default);
                    binder.Refresh();
                }
            }
            GcAllocCounter.AssertZero(Drive, Drive);
        }

        [UnityTest]
        public IEnumerator Capture()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M08_CAPTURE");
            // WORKING_VALUE: fixture, independent of the vehicle in the control camera.
            model.ReadVehicle(new CabDisplayState { SpeedKmh = 49, DrivingMinutes = 14, ClockMinutes = 484,
                ParkingBrake = true, AirLowWarning = true }, new HudWarningInput { RoadLimitHeightCm = 380 });
            model.Cab[3] = model.Route[0] = "W prawo";
            model.Route[1] = "670 m";
            model.Route[2] = "Tykocin";
            model.Route[3] = "08:35";
            model.Route[4] = "Na trasie";
            model.Views[0] = "Aktywna";
            model.Views[1] = model.Views[2] = "Nieaktywna";
            model.Views[3] = "Oba";
            model.SwitchView = model.Resolve = model.OpenMap = model.CycleCamera = model.Profile = () => { };
            foreach (string skin in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(skin, false);
                foreach (var page in Pages)
                {
                    using var current = new Binder(root, page, model);
                    for (int frame = 0; frame < 8; frame++) yield return null;
                    var bounds = root.Q(className: "m08").worldBound;
                    Assert.IsTrue(bounds.height > 100 && bounds.yMin >= 0 && bounds.yMax <= layer.height, bounds.ToString());
                    if (string.IsNullOrEmpty(dir)) continue;
                    var before = RenderTexture.active;
                    var image = new Texture2D(layer.width, layer.height, TextureFormat.RGBA32, false);
                    try
                    {
                        RenderTexture.active = layer;
                        image.ReadPixels(new Rect(0, 0, layer.width, layer.height), 0, 0);
                        image.Apply();
                        File.WriteAllBytes(Path.Combine(dir, skin + "-" + page.Page + ".png"), image.EncodeToPNG());
                    }
                    finally { RenderTexture.active = before; Object.Destroy(image); }
                }
            }
        }
    }
}
