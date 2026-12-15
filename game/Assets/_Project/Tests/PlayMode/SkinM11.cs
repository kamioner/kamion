using System;
using System.Collections;
using System.IO;
using Game.Controls;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using Game.Core;
using Game.Gameplay;
using Game.UI.Skins;
using Game.UI.Skins.M11;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class SkinM11
    {
        string original;
        PanelSettings panel;
        GameObject owner;
        VisualElement host;

        [SetUp]
        public void Open()
        {
            original = SkinCatalog.Current.Info.id;
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M11 test");
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host = document.rootVisualElement;
        }

        [TearDown]
        public void Close()
        {
            SkinCatalog.Select(original, false);
            owner.SetActive(false);
            Object.Destroy(owner);
            Object.Destroy(panel);
        }

        void Submit(string name)
        {
            var button = host.Q<Button>(name);
            Assert.IsTrue(button.enabledSelf, name);
            button.Focus();
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        [TestCase("rampa")]
        [TestCase("zaladunek")]
        [TestCase("czynnosci")]
        [TestCase("rozladunek")]
        public void TemplatesAndEmptyState(string page)
        {
            foreach (string skin in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(skin, false);
                Assert.AreEqual(skin, SkinCatalog.Current.Info.id);
                using var binder = new M11Binder(host, new M11Model(page), null);
                M11Contract.Validate(host, page);
                host.Query<Button>().ForEach(b => Assert.AreEqual(b.name == "back", b.enabledSelf));
            }
            var tree = M11Contract.Create(SkinCatalog.Current, page,
                path => path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path));
            tree.Add(new Button { name = "back" });
            Assert.Throws<FormatException>(() => M11Contract.Validate(tree, page));
        }

        [UnityTest]
        public IEnumerator NavigateSwitchAndReturn()
        {
            SkinCatalog.Select("dysp", false);
            int chosen = 0;
            var opener = new Button();
            host.Add(opener);
            var model = new M11Model("czynnosci");
            var flow = new DeliveryFlow(Guid.NewGuid(), "test");
            model.Activities(new M11Model.Step("Rozładuj", null, "Najpierw sprzęgnij"),
                new M11Model.Step("Sprzęgnij", () =>
                {
                    if (flow.TryApply(flow.DeliveryId, 0, DeliveryFlow.Event.Coupled)) chosen++;
                }));
            using var binder = new M11Binder(host, model, null, opener);
            yield return null;
            Assert.IsFalse(host.Q<Button>("action-wybierz").enabledSelf);
            Submit("next");
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual(1, model.Index);
            Assert.AreSame(host.Q<Button>("next"), host.panel.focusController.focusedElement);
            Submit("action-wybierz");
            Assert.AreEqual(1, chosen);
            Submit("back");
            yield return null;
            Assert.AreSame(opener, host.panel.focusController.focusedElement);
        }

        [Test]
        public void ManeuverAndDelivery()
        {
            int calls = 0;
            Action confirm = () => calls++;
            var ramp = new M11Model("rampa");
            var bay = new DockEnvelope.Footprint(0, 0, 0, 4, 16);
            bool fits = DockEnvelope.Fits(bay, bay, 0);
            ramp.Ramp("0°", "0 m", fits, null, confirm, confirm);
            using (new M11Binder(host, ramp, null))
            {
                Submit("action-koryguj");
                Submit("action-zatrzymaj");
                Assert.AreEqual(2, calls);
            }
            var load = new M11Model("zaladunek");
            Guid id = Guid.NewGuid();
            load.Load("Test", id, Guid.Empty, true, confirm);
            using (new M11Binder(host, load, null))
            {
                Submit("action-potwierdz");
                load.Load("Test", id, id, true, confirm);
                Assert.IsFalse(host.Q<Button>("action-potwierdz").enabledSelf);
                Assert.AreEqual(3, calls);
            }
            var unload = new M11Model("rozladunek");
            using (new M11Binder(host, unload, null))
            {
                var yard = YardGuidance.Evaluate(1, 0, "A");
                unload.Unload(default, yard, "Włącz postojowy", confirm);
                Assert.IsFalse(host.Q<Button>("action-rozladuj").enabledSelf);
                var hud = new HudWarningInput { ParkingBrake = true };
                var gate = UnloadGate.Evaluate(true, fits, true, hud.ParkingBrake);
                unload.Unload(hud, yard, gate == UnloadGate.Result.Ready ? null : "Blokada", confirm);
                Submit("action-rozladuj");
                Assert.AreEqual(4, calls);
            }
        }

        [Test]
        public void WarmDrivingReadings()
        {
            var model = new M11Model("rampa");
            using var binder = new M11Binder(host, model, null);
            Action update = () =>
            {
                for (int i = 0; i < 500; i++)
                    model.Ramp("0°", (i & 1) == 0 ? "2 m" : "1 m", false, "Koryguj", null, null);
            };
            GcAllocCounter.AssertZero(update, update);
        }

        [UnityTest]
        public IEnumerator MovingRig()
        {
            // WORKING_VALUE: synthetic yard and initial speed, independent of generated art prefabs.
            var slab = new GameObject("Yard").AddComponent<BoxCollider>();
            slab.transform.SetParent(owner.transform);
            slab.transform.position = Vector3.down * 0.5f;
            slab.size = new Vector3(100, 1, 100);
            slab.gameObject.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            var truck = new GameObject("Truck").AddComponent<VehicleBody>();
            truck.transform.SetParent(owner.transform);
            truck.Initialize(VehicleDataAsset.LoadDefault());
            var trailer = new GameObject("Trailer").AddComponent<TrailerBody>();
            trailer.transform.SetParent(owner.transform);
            trailer.Initialize(truck.Data, CargoPreset.Empty, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            CombinationPlacement.Tractor(truck.Model, Vector3.zero, Quaternion.identity, out var p, out var q);
            truck.SetPose(p, q);
            CombinationPlacement.Coupled(truck.Model, p, q, trailer.Model, 0, out var tp, out var tq);
            trailer.SetPose(tp, tq);
            Physics.SyncTransforms();
            var model = new M11Model("rampa");
            using var binder = new M11Binder(host, model, null);
            truck.Body.linearVelocity = trailer.Body.linearVelocity = Vector3.forward * 3f;
            Action update = () =>
            {
                for (int i = 0; i < 500; i++)
                    model.Ramp("0°", (i & 1) == 0 ? "2 m" : "1 m", false, "Koryguj", null, null);
            };
            update();
            yield return new WaitForFixedUpdate();
            float speed = truck.Body.linearVelocity.z;
            Assert.Greater(speed, 0f);
            GcAllocCounter.AssertZero(update, update);
            Debug.Log($"M11 MovingRig {speed:F2} m/s, 500 updates, GC.Alloc = 0");
        }

        // Optional QA fixture. Inputs are High chase-hud captures from visual-qa.
        [UnityTest]
        public IEnumerator Overlay()
        {
            string dir = Environment.GetEnvironmentVariable("KAMION_M11_CAPTURE");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("KAMION_M11_CAPTURE");
            var scene = new Texture2D(2, 2);
            var target = new RenderTexture(1920, 1080, 24);
            var frame = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            panel.targetTexture = target;
            try
            {
                foreach (string weather in new[] { "clear", "overcast" })
                {
                    Assert.IsTrue(scene.LoadImage(File.ReadAllBytes(Path.Combine(dir, weather + ".png"))));
                    host.style.backgroundImage = scene;
                    foreach (string skin in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(skin, false);
                        foreach (string page in new[] { "rampa", "zaladunek", "czynnosci", "rozladunek" })
                        {
                            var model = new M11Model(page);
                            Action sample = () => { };
                            // WORKING_VALUE: sample readings for typography only.
                            switch (page)
                            {
                                case "rampa": model.Ramp("Kąt   4°", "Do rampy   2,3 m", false, "Wyrównaj naczepę", sample, sample); break;
                                case "zaladunek": model.Load("Palety chłodnicze", Guid.NewGuid(), Guid.Empty, true, sample); break;
                                case "czynnosci": model.Activities(new M11Model.Step("Sprawdź manifest", sample),
                                    new M11Model.Step("Rozładuj", null, "Zatrzymaj pojazd")); break;
                                case "rozladunek": model.Unload(new HudWarningInput { ParkingBrake = true },
                                    YardGuidance.Evaluate(1, 1, "A"), null, sample); break;
                            }
                            using var binder = new M11Binder(host, model, null);
                            yield return null;
                            yield return null;
                            var old = RenderTexture.active;
                            try
                            {
                                RenderTexture.active = target;
                                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                                File.WriteAllBytes(Path.Combine(dir, $"{skin}-{weather}-{page}.png"), frame.EncodeToPNG());
                            }
                            finally { RenderTexture.active = old; }
                        }
                    }
                }
            }
            finally
            {
                panel.targetTexture = null;
                Object.Destroy(target);
                Object.Destroy(scene);
                Object.Destroy(frame);
            }
        }
    }
}
