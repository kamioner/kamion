using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M12;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM12
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M12Binder panel;
        int closed;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M12");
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

        [TestCase("kwit")]
        [TestCase("ocena-klienta")]
        [TestCase("ladowanie")]
        [TestCase("streaming")]
        public void TemplatesAndMissingList(string page)
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                Assert.NotNull(Resources.Load<VisualTreeAsset>(SkinCatalog.Current.Root + "M12/" + page));
                M12Contract.Create(SkinCatalog.Current, page);
            }
            int requests = 0;
            M12Contract.Create(SkinCatalog.Current, page, path =>
            {
                requests++;
                return path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path);
            });
            Assert.AreEqual(2, requests);
        }

        [UnityTest]
        public IEnumerator ReceiptAndHistory()
        {
            var opener = new Button();
            root.Add(opener);
            int visits = 0;
            panel = new M12Binder(root, M12Model.Receipt(480m, 78m), () => closed++, () => visits++, opener);
            yield return null;
            Submit("historia");
            yield return null;
            Assert.AreEqual(1, visits);
            opener.Focus();
            panel.ReturnFromHistory();
            yield return null;
            Assert.AreSame(root.Q<Button>("action-historia"), root.panel.focusController.focusedElement);
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual("402,00 PLN", root.Q<Label>("data-wynik").text);
            Assert.AreSame(root.Q<Button>("action-historia"), root.panel.focusController.focusedElement);
            Submit("zamknij");
            yield return null;
            Assert.AreEqual(1, closed);
            Assert.AreSame(opener, root.panel.focusController.focusedElement);
        }

        [UnityTest]
        public IEnumerator MissingDataAndNext()
        {
            panel = new M12Binder(root, M12Model.Receipt(null, null));
            Assert.AreEqual("—", root.Q<Label>("data-wynik").text);
            Assert.IsFalse(root.Q<Button>("action-historia").enabledSelf);
            panel.Dispose();
            panel = new M12Binder(root, M12Model.Feedback(null, 0), () => closed++);
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual("Brak uwag", root.Q<Label>("data-uwagi").text);
            Assert.AreEqual("0", root.Q<Label>("data-liczba-wyplat").text);
            Submit("dalej");
            yield return null;
            Assert.AreEqual(1, closed);
        }

        [UnityTest]
        public IEnumerator BackOnlyOnError()
        {
            var model = M12Model.Loading(default);
            panel = new M12Binder(root, model, () => closed++);
            yield return null;
            Assert.AreEqual(DisplayStyle.None, root.Q<Button>().resolvedStyle.display);
            Submit("wroc-przy-bledzie");
            yield return null;
            Assert.AreEqual(0, closed);
            model.Stage("Błąd odczytu", true);
            yield return null;
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual("Błąd odczytu", root.Q<Label>("data-etap").text);
            Assert.AreSame(root.Q<Button>(), root.panel.focusController.focusedElement);
            Submit("wroc-przy-bledzie");
            yield return null;
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void OnlyBlockedPortal()
        {
            var model = M12Model.Streaming();
            panel = new M12Binder(root, model);
            model.Portal(false, false);
            Assert.AreEqual(DisplayStyle.None, root[0].style.display.value);
            model.Portal(false, true);
            SkinCatalog.Select("list", false);
            Assert.AreEqual(DisplayStyle.Flex, root[0].style.display.value);
            Assert.IsFalse(root.Q<Button>().enabledSelf);
            model.Portal(true, true);
            Assert.AreEqual(DisplayStyle.None, root[0].style.display.value);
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

                var model = M12Model.Streaming();
                panel = new M12Binder(root, model);
                System.Action sample = () => model.Portal(false, truck.SpeedKmh <= 0);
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
                Debug.Log($"[M12] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M12_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            // WORKING_VALUE fixtures for visual QA only.
            var load = M12Model.Loading(new BootRegionChoice("lab", "Plac treningowy", "", true, null));
            load.Stage("Nie udało się wczytać regionu", true);
            var stream = M12Model.Streaming();
            stream.Portal(false, true);
            var pages = new[] { M12Model.Receipt(480m, 78m),
                M12Model.Feedback("Odbiór bez zastrzeżeń.", 1), load, stream };
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (var page in pages)
                {
                    panel?.Dispose();
                    SkinCatalog.Select(id, false);
                    panel = new M12Binder(root, page, () => { }, () => { });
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
