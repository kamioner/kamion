using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI;
using Game.UI.Navigation;
using Game.UI.Skins;
using Game.UI.Skins.M13;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM13
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M13Binder panel;
        int closed;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M13");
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

        void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            var button = root.Q<Button>("action-" + name);
            evt.target = button;
            button.SendEvent(evt);
        }

        [TestCase("pauza")]
        [TestCase("dialog")]
        [TestCase("mandat")]
        [TestCase("powiadomienie")]
        public void NamesAndFallback(string page)
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                Assert.NotNull(Resources.Load<VisualTreeAsset>(SkinCatalog.Current.Root + "M13/" + page));
                _ = new M13Contract(SkinCatalog.Current, page);
            }
            int requests = 0;
            _ = new M13Contract(SkinCatalog.Current, page, path =>
            {
                requests++;
                return path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path);
            });
            Assert.AreEqual(2, requests);
        }

        [UnityTest]
        public IEnumerator PauseReturn()
        {
            var opener = new Button();
            root.Add(opener);
            int options = 0, saves = 0;
            panel = new M13Binder(root, M13Model.Pause(null, () => closed++, () => options++, () => saves++), opener);
            yield return null;
            Assert.AreEqual("Brak aktywnego kursu", root.Q<Label>("data-aktywny-kurs").text);
            Submit("opcje");
            opener.Focus();
            panel.ReturnFocus();
            yield return null;
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreSame(root.Q<Button>("action-opcje"), root.panel.focusController.focusedElement);
            Submit("zapisz");
            Submit("wznow");
            yield return null;
            Assert.AreSame(opener, root.panel.focusController.focusedElement);
            Assert.AreEqual((1, 1, 1), (options, saves, closed));
        }

        [UnityTest]
        public IEnumerator Decision()
        {
            int accepted = 0;
            panel = new M13Binder(root, M13Model.Dialog(null, null, () => closed++, () => accepted++));
            yield return null;
            Assert.IsFalse(root.Q<Button>("action-potwierdz").enabledSelf);
            Submit("anuluj");
            panel = new M13Binder(root, M13Model.Dialog("Skutek", "Wybór", () => closed++, () => accepted++));
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual("Wybór", root.Q<Label>("data-wybor").text);
            Submit("potwierdz");
            Assert.AreEqual((1, 1), (closed, accepted));
        }

        [UnityTest]
        public IEnumerator StopRequired()
        {
            bool parked = false;
            foreach (bool fine in new[] { true, false })
            {
                string key = fine ? "obejrzyj-po-zatrzymaniu" : "otworz-na-postoju";
                panel = new M13Binder(root, fine ? M13Model.Fine(null, null, () => true, () => closed++)
                    : M13Model.TripNotice(null, () => true, () => closed++));
                Assert.IsFalse(root.Q<Button>().enabledSelf);
                panel.Dispose();
                int before = closed;
                panel = new M13Binder(root, fine ? M13Model.Fine("Powód", 15m, () => parked, () => closed++)
                    : M13Model.Notice("Wynik", () => parked, () => closed++));
                Assert.IsFalse(root.Q<Button>().enabledSelf);
                parked = true;
                panel.Refresh();
                SkinCatalog.Select(fine ? "list" : "dysp", false);
                yield return null;
                Assert.IsTrue(root.Q<Button>().enabledSelf);
                if (fine) Assert.AreEqual("15,00 PLN", root.Q<Label>("data-kwota").text);
                parked = false;
                Submit(key);
                Assert.AreEqual(before, closed);
                parked = true;
                Submit(key);
                Assert.AreEqual(before + 1, closed);
                parked = false;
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

                var model = M13Model.Notice(NavText.CargoNoLegalRoute, () => truck.SpeedKmh == 0, () => closed++);
                panel = new M13Binder(root, model);
                System.Action sample = panel.Refresh;
                int samples = 0;
                Assert.Greater(GcAllocCounter.Count(() => System.GC.KeepAlive(new byte[64])), 0);
                for (int step = 0; step < 600; step++)
                {
                    truck.Input.Throttle = Mathf.Clamp01((30f - (float)truck.SpeedKmh) * 0.15f);
                    truck.Tick(dt);
                    Physics.Simulate(dt);
                    Assert.Greater(truck.SpeedKmh, 0);
                    if (step < 100) sample();
                    else samples += GcAllocCounter.Count(sample);
                }
                Debug.Log($"[M13] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M13_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            // WORKING_VALUE fixtures for visual QA only.
            var nav = owner.AddComponent<NavigationService>();
            nav.StartTrip(new NavTrip(NavTripsData.LoadDefault().trips[0], _ => (true, 0d, 0d)), 0, 0, false);
            var pages = new[] {
                M13Model.Pause(nav, () => {}, () => {}, () => {}),
                M13Model.Dialog("Po anulowaniu wrócą poprzednie ustawienia obrazu.", "Zachować nowy tryb obrazu?", () => {}, () => {}),
                M13Model.Fine("Przekroczenie prędkości", 150m, () => true, () => {}),
                M13Model.Notice(NavText.CargoNoLegalRoute, () => true, () => {}) };
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (var page in pages)
                {
                    panel?.Dispose();
                    SkinCatalog.Select(id, false);
                    panel = new M13Binder(root, page);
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
                    File.WriteAllBytes(Path.Combine(dir, id + "-" + page.Page + ".png"), image.EncodeToPNG());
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
