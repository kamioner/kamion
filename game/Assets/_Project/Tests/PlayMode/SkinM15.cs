using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M15;
using Game.UI.Skins.M04;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM15
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M15Binder panel;


        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M15");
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

        [TestCase("salon")]
        [TestCase("tuning")]
        [TestCase("umiejetnosci")]
        [TestCase("osiagniecia")]
        public void TemplatesAndMissingList(string page)
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                Assert.NotNull(Resources.Load<VisualTreeAsset>(SkinCatalog.Current.Root + "M15/" + page));
                _ = new M15Contract(SkinCatalog.Current, page);
            }
            int requests = 0;
            _ = new M15Contract(SkinCatalog.Current, page, path =>
            {
                requests++;
                return path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path);
            });
            Assert.AreEqual(2, requests);
        }

        [Test]
        public void Empty()
        {
            foreach (var m in new[] { M15Model.Salon(null, null, null, null),
                M15Model.Tuning(null, null, null, null, null), M15Model.Skill(null, null, null),
                M15Model.Goals(null) })
            {
                using var view = new M15Binder(root, m);
                Assert.AreEqual("Brak danych", root.Q<Label>(className: "value").text);
                root.Query<Button>().ForEach(b => { if (b.name?.StartsWith("action-") == true) Assert.IsFalse(b.enabledSelf); });
            }
        }

        // WORKING_VALUE fixtures for the missing commercial and career services.
        static Client Ready => new Client("A", "Magazyn", Client.Threshold);
        static Client Pending => new Client("B", "Tartak", Client.Threshold - 1);

        [UnityTest]
        public IEnumerator ActionsAndReturn()
        {
            var opener = new Button();
            root.Add(opener);
            var data = VehicleDataAsset.LoadDefault();
            var models = new[] { M15Model.Salon(data, null, data, null),
                M15Model.Skill(Ready, "Stały klient", () => true),
                M15Model.Goals(new[] { Ready, Pending }) };
            foreach (var m in models)
            {
                SkinCatalog.Select("dysp", false);
                panel = new M15Binder(root, m, opener);
                yield return null;
                Submit(m.Page switch { "salon" => "action-porownaj", "umiejetnosci" => "action-wybierz", _ => "action-filtruj" });
                Assert.IsTrue(m.Active);
                SkinCatalog.Select("list", false);
                yield return null;
                Assert.IsTrue(m.Active);
                if (m.Page == "salon") StringAssert.Contains(m.Value, root.Q<Label>("message").text);
                if (m.Page == "umiejetnosci") Assert.IsFalse(root.Q<Button>("action-wybierz").enabledSelf);
                if (m.Page == "osiagniecia")
                {
                    StringAssert.DoesNotContain(Pending.Name, root.Q<Label>("data-cele").text);
                    Submit("action-filtruj");
                    StringAssert.Contains(Pending.Name, root.Q<Label>("data-cele").text);
                }
                Submit("back");
                yield return null;
                Assert.AreSame(opener, root.panel.focusController.focusedElement);
            }
            Assert.IsFalse(M15Model.Skill(Pending, "Stały klient", () => true).CanAct);
        }

        [UnityTest]
        public IEnumerator PreviewCommitAndCancel()
        {
            bool preview = false;
            int calls = 0;
            var data = VehicleDataAsset.LoadDefault();
            var m = M15Model.Tuning(data, 10m, 20m, state => preview = state, () => ++calls == 2);
            panel = new M15Binder(root, m);
            yield return null;
            Assert.IsFalse(m.CanConfirm);
            Submit("action-przymierz");
            Assert.IsTrue(preview);
            root.Q<Button>("action-zatwierdz").Focus();
            yield return null;
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreSame(root.Q<Button>("action-zatwierdz"), root.panel.focusController.focusedElement);
            Submit("action-zatwierdz");
            Assert.IsTrue(m.CanConfirm);
            Submit("action-zatwierdz");
            m.Confirm();
            Assert.AreEqual(2, calls);
            Submit("back");
            m = M15Model.Tuning(data, null, 20m, state => preview = state, () => true);
            panel = new M15Binder(root, m);
            yield return null;
            Submit("action-przymierz");
            Assert.IsFalse(m.CanConfirm);
            panel.SampleMotion(true);
            Assert.IsFalse(preview);
            panel.SampleMotion(false);
            Submit("action-przymierz");
            Assert.IsTrue(preview);
            Submit("back");
            Assert.IsFalse(preview);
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

                var model = M15Model.Tuning(data, null, null, _ => { }, null);
                panel = new M15Binder(root, model);
                System.Action sample = () => panel.SampleMotion(truck.SpeedKmh > 0);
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
                Debug.Log($"[M15] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M15_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            // DrivingLab's art prefab is not shipped in every checkout.
            var truck = GrayboxTractorBuilder.Build(VehicleDataAsset.LoadDefault(), null,
                GrayboxMaterials.CreateRuntime());
            truck.transform.SetParent(owner.transform);
            truck.enabled = false;
            truck.GetComponent<Rigidbody>().isKinematic = true;
            var light = new GameObject("Studio").AddComponent<Light>();
            light.transform.SetParent(owner.transform);
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(40, -110, 0);
            var nav = Game.UI.Navigation.NavigationService.Install(owner, truck.transform,
                truck.GetComponent<Rigidbody>(), null, "bialystok-industrial-c");
            // Let URP finish initial material setup before the single-shot camera render.
            for (int i = 0; i < 15; i++) yield return null;
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            // WORKING_VALUE fixtures for visual QA only.
            var data = VehicleDataAsset.LoadDefault();
            System.Func<M15Model>[] pages = {
                () => M15Model.ShowCurrent(nav, truck, null, null, null),
                () => M15Model.Tuning(data, null, null, _ => { }, null),
                () => M15Model.Skill(Ready, "Stały klient", () => true),
                () => M15Model.Goals(new[] { Ready, Pending }) };
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (var create in pages)
                {
                    panel?.Dispose();
                    SkinCatalog.Select(id, false);
                    var page = create();
                    if (page.Page == "salon") Assert.IsTrue(page.Photo);
                    panel = new M15Binder(root, page);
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
