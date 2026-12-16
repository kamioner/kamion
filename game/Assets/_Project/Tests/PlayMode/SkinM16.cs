using System.Collections;
using System.IO;
using System.Linq;
using Game.UI.Navigation;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M16;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM16
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M16Binder panel;


        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M16");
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

        void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            var button = root.Q<Button>(name);
            evt.target = button;
            button.SendEvent(evt);
        }

        bool ready;

        NavigationService Navigation()
        {
            var nav = owner.AddComponent<NavigationService>();
            nav.enabled = false;
            nav.TripIds = new[] { "a", "b" };
            nav.TripLabels = new[] { "Palety  ·  Białystok", "Tarcica  ·  Białystok" };
            nav.RequestTrip = _ => { };
            return nav;
        }

        static M16Model Freight(NavigationService nav)
        {
            // WORKING_VALUE test offers
            var index = new BackhaulIndex(new[] { ("a", "mill", "base", true), ("b", "mill", "base", true),
                ("c", "mill", "base", false) });
            return M16Model.Freight("Białystok", index.Find("mill", "base"), nav, id => id == "a" ? 350m : 540m);
        }

        [UnityTest]
        public IEnumerator ActionsAndFocus()
        {
            var opener = new Button();
            root.Add(opener);
            var session = M16Model.Network();
            int joined = 0, left = 0;
            session.Session(false, "Rozłączono", null, () => joined++, null);
            panel = new M16Binder(root, session, null, opener);
            yield return null;
            Submit("action-dolacz");
            yield return null;
            Assert.AreEqual(1, joined);
            session.Session(true, "Połączono", new[] { "Anna" }, null, () => left++);
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual("Anna", root.Q<Label>("data-uczestnicy").text);
            Submit("action-wyjdz");
            yield return null;
            Assert.AreEqual(1, left);
            Submit("back");
            yield return null;
            Assert.AreSame(opener, root.panel.focusController.focusedElement);

            string mapped = null;
            panel = new M16Binder(root, M16Model.Provinces(new[] {
                new BootRegionChoice("x", "X", "", false, null),
                new BootRegionChoice("y", "Y", "", true, null) }, id => mapped = id));
            Assert.IsFalse(root.Q<Button>("action-wybierz-na-mapie").enabledSelf);
            Submit("choice-1");
            yield return null;
            SkinCatalog.Select("dysp", false);
            yield return null;
            Submit("action-wybierz-na-mapie");
            yield return null;
            Assert.AreEqual("y", mapped);
        }

        [UnityTest]
        public IEnumerator PaymentsAndDraft()
        {
            string path = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            decimal saved = 0;
            try
            {
                var ledger = new DeliveryLedger(path);
                var delivery = ledger.Accept("a", 900m);
                ledger.ConfirmUnload(delivery, 150m);
                Assert.AreEqual(DeliveryLedger.Result.AlreadyPaid, ledger.ConfirmUnload(delivery, 150m));
                ledger.Accept("b", 0m);
                panel = new M16Binder(root, M16Model.Target(null,
                    ledger.Read().Deliveries.Select(d => d.Payment), value => { saved = value; return true; }));
                Assert.AreEqual("Przychód   150,00 PLN", root.Q<Label>("data-wykonanie").text);
                root.Q<TextField>().value = "-1";
                Assert.IsFalse(root.Q<Button>("action-ustaw").enabledSelf);
                root.Q<TextField>().value = "222,50";
                SkinCatalog.Select("list", false);
                yield return null;
                Assert.AreEqual("222,50", root.Q<TextField>().value);
                Submit("action-ustaw");
                yield return null;
                Assert.AreEqual(222.5m, saved);
                root.Q<TextField>().value = "300";
                Submit("action-zmien");
                yield return null;
                Assert.AreEqual(300m, saved);
                StringAssert.Contains("50", root.Q<Label>("data-wykonanie").text.Split('·')[1]);
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".lock");
            }
        }

        [UnityTest]
        public IEnumerator CompareExpireAndRequest()
        {
            var nav = Navigation();
            string selected = null;
            nav.RequestTrip = id => selected = id;
            panel = new M16Binder(root, Freight(nav));
            Submit("action-porownaj");
            yield return null;
            Submit("choice-1");
            yield return null;
            SkinCatalog.Select("list", false);
            yield return null;
            StringAssert.Contains("540,00", root.Q<Button>("choice-1").text);
            nav.TripIds = new[] { "a" };
            Submit("action-przyjmij");
            yield return null;
            Assert.IsNull(selected);
            Submit("choice-0");
            yield return null;
            Submit("action-przyjmij");
            yield return null;
            Assert.AreEqual("a", selected);
            Assert.IsFalse(root.Q<Button>("action-przyjmij").enabledSelf);
        }

        [Test]
        public void Empty()
        {
            foreach (var model in new[] { M16Model.Network(), M16Model.Provinces(null, null),
                M16Model.Target(null, null, null), M16Model.Freight(null, null, null, null) })
            {
                using var empty = new M16Binder(root, model);
                foreach (var button in root.Query<Button>().ToList())
                    if (button.name.StartsWith("action-")) Assert.IsFalse(button.enabledSelf, button.name);
            }
        }

        [TestCase("siec")]
        [TestCase("wojewodztwa")]
        [TestCase("cel-przychodu")]
        [TestCase("fracht-powrotny")]
        public void TemplatesAndMissingList(string page)
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                Assert.NotNull(Resources.Load<VisualTreeAsset>(SkinCatalog.Current.Root + "M16/" + page));
                M16Contract.Create(SkinCatalog.Current, page);
            }
            int requests = 0;
            M16Contract.Create(SkinCatalog.Current, page, path =>
            {
                requests++;
                return path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path);
            });
            Assert.AreEqual(2, requests);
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

                var model = Freight(Navigation());
                panel = new M16Binder(root, model);
                System.Action sample = () => { ready = model.CanRequest; };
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
                Debug.Log($"[M16] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
                Assert.IsTrue(truck.Coupled);
                Assert.Greater(truck.SpeedKmh, 0);
                Assert.IsTrue(ready);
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M16_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            // WORKING_VALUE fixtures for visual QA only.
            var network = M16Model.Network();
            network.Session(true, "Połączono", new[] { "Ania", "Marek" }, null, () => { });
            var catalog = RegionCatalog.Load();
            var regions = (catalog?.regions ?? System.Array.Empty<RegionCatalog.Region>()).Take(5).Select(r =>
                new BootRegionChoice(r.id, r.label, r.description, Application.CanStreamedLevelBeLoaded(Game.World.RegionScenes.SceneNameFor(r.id)), null, r.group, r.noStart));
            var pages = new[] { network, M16Model.Provinces(regions, _ => { }),
                M16Model.Target(12000m, new decimal?[] { 8430m }, _ => true), Freight(Navigation()) };
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (var page in pages)
                {
                    panel?.Dispose();
                    SkinCatalog.Select(id, false);
                    panel = new M16Binder(root, page);
                    var old = RenderTexture.active;
                    RenderTexture.active = layer;
                    GL.Clear(true, true, Color.clear);
                    RenderTexture.active = old;
                    for (int i = 0; i < 10; i++) yield return null;
                    if (page.Page == "wojewodztwa" && root.Q("choice-4") != null)
                        Assert.LessOrEqual(root.Q("choice-4").worldBound.yMax, root.Q("data-dostep").worldBound.yMin);
                    Assert.Greater(root.Q<ScrollView>().resolvedStyle.height, 0);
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
