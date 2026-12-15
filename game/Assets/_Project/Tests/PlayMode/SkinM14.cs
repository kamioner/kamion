using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M14;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM14
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M14Binder panel;
        int closed;
        string profile;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M14");
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = settings;
            root = document.rootVisualElement;
            closed = 0;
            profile = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"))).FullName;
        }

        [TearDown]
        public void Teardown()
        {
            panel?.Dispose();
            File.Delete(Path.Combine(profile, RouteBookmark.FileName));
            Directory.Delete(profile);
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

        [TestCase("blad-zapisu")]
        [TestCase("odzyskanie-planu")]
        [TestCase("kadra")]
        [TestCase("garaze")]
        public void TemplatesAndMissingList(string page)
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                Assert.NotNull(Resources.Load<VisualTreeAsset>(SkinCatalog.Current.Root + "M14/" + page));
                new M14Contract(SkinCatalog.Current, page);
            }
            int requests = 0;
            new M14Contract(SkinCatalog.Current, page, path =>
            {
                requests++;
                return path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path);
            });
            Assert.AreEqual(2, requests);
        }

        // WORKING_VALUE synthetic offers and stops, isolated from the active profile.
        M14Model[] Examples(System.Func<bool> command)
        {
            RouteBookmark.Save(profile, new[] { "Białystok", "Łapy", "Białystok" }, 2);
            return new[]
            {
                M14Model.SaveError("Brak miejsca na dysku", DriveCheckpoint.CurrentVersion, command, command),
                M14Model.Recover(profile, _ => command()),
                M14Model.Staff("Anna Nowak", "42 zł/h", command),
                M14Model.Garage(new BootRegionChoice("lab", "Plac treningowy", "", true, null), 4, command)
            };
        }

        [UnityTest]
        public IEnumerator CommandsAndReturnFocus()
        {
            var opener = new Button();
            root.Add(opener);
            int count = 0;
            string[] actions = { "ponow", "przywroc", "zatrudnij", "kup" };
            var pages = Examples(() => { count++; return true; });
            for (int i = 0; i < pages.Length; i++)
            {
                panel = new M14Binder(root, pages[i], () => closed++, opener);
                yield return null;
                Submit(actions[i]);
                yield return null;
                Assert.AreEqual(i + 1, count);
                Assert.AreEqual(count, closed);
                Assert.AreSame(opener, root.panel.focusController.focusedElement);
            }
        }

        [UnityTest]
        public IEnumerator RetryAndKeepAfterSwitch()
        {
            int retries = 0, kept = 0;
            var model = M14Model.SaveError("Błąd dysku", DriveCheckpoint.CurrentVersion,
                () => { retries++; return false; }, () => { kept++; return true; });
            panel = new M14Binder(root, model);
            yield return null;
            Submit("ponow");
            yield return null;
            Assert.AreEqual(1, retries);
            Assert.IsNotEmpty(model.Message);
            const string keep = "action-zachowaj-poprzedni";
            root.Q<Button>(keep).Focus();
            yield return null;
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreSame(root.Q<Button>(keep), root.panel.focusController.focusedElement);
            Assert.AreEqual(model.Message, root.Q<Label>("message").text);
            Assert.AreEqual("Błąd dysku", root.Q<Label>("data-zawieszony-zapis").text);
            Submit("zachowaj-poprzedni");
            yield return null;
            Assert.AreEqual(1, kept);
            Assert.AreEqual(1, retries);
        }

        [Test]
        public void MissingCohortAndInsufficientFunds()
        {
            using (new M14Binder(root, M14Model.FromHeaders("Błąd", DriveCheckpoint.CurrentVersion,
                () => true, "alpha", new SaveCohort.Header[0], _ => true)))
                Assert.False(root.Q<Button>("action-zachowaj-poprzedni").enabledSelf);
            using (new M14Binder(root, M14Model.Staff("A", "42 zł/h", () => true, 0m, 1m)))
                Assert.False(root.Q<Button>("action-zatrudnij").enabledSelf);
        }

        [Test]
        public void EmptyAndProtected()
        {
            bool Unexpected() => throw new System.InvalidOperationException();
            foreach (var model in new[] {
                M14Model.SaveError(null, null, Unexpected, Unexpected),
                M14Model.Recover(profile, _ => Unexpected()),
                M14Model.Staff(null, null, Unexpected),
                M14Model.Garage(default, 0, Unexpected) })
            {
                using var view = new M14Binder(root, model);
                foreach (var button in root.Query<Button>().ToList())
                    if (button.name != "back") Assert.False(button.enabledSelf);
                Assert.IsNotEmpty(model.First);
            }
            foreach (int? version in new int?[] { null, DriveCheckpoint.CurrentVersion + 1 })
            {
                using var view = new M14Binder(root, M14Model.SaveError("Chroniony", version, Unexpected, () => true));
                Assert.False(root.Q<Button>("action-ponow").enabledSelf);
                Assert.True(root.Q<Button>("action-zachowaj-poprzedni").enabledSelf);
            }
        }

        [UnityTest]
        public IEnumerator RestoreExactSnapshot()
        {
            RouteBookmark.Save(profile, new[] { "A", "B", "A" }, 2);
            RouteBookmark result = null;
            panel = new M14Binder(root, M14Model.Recover(profile, saved => { result = saved; return true; }));
            yield return null;
            StringAssert.Contains("3. A", root.Q<Label>("data-ostatnia-pelna-lista").text);
            Submit("przywroc");
            yield return null;
            CollectionAssert.AreEqual(new[] { "A", "B", "A" }, result.StopIds);
            Assert.AreEqual(2, result.VisitIndex);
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

                panel = new M14Binder(root, Examples(() => false)[0]);
                System.Action sample = () =>
                {
                    truck.Input.Throttle = Mathf.Clamp01((30f - (float)truck.SpeedKmh) * 0.15f);
                    truck.Tick(dt);
                    Physics.Simulate(dt);
                };
                int samples = 0;
                Assert.Greater(GcAllocCounter.Count(() => System.GC.KeepAlive(new byte[64])), 0);
                for (int step = 0; step < 600; step++)
                {
                    if (step < 100) sample();
                    else samples += GcAllocCounter.Count(sample);
                }
                Debug.Log($"[M14] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
                Assert.IsTrue(truck.Coupled);
                Assert.Greater(truck.SpeedKmh, 0);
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M14_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            // WORKING_VALUE fixtures for visual QA only.
            var pages = Examples(() => true);
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (var page in pages)
                {
                    panel?.Dispose();
                    SkinCatalog.Select(id, false);
                    panel = new M14Binder(root, page);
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
