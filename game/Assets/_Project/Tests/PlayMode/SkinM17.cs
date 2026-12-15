using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M17;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using Entry = Game.UI.Skins.M17.M17Model.Entry;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM17
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        M17Binder panel;


        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M17");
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

        string[] sent;
        void Send(string[] ids) => sent = ids;

        // WORKING_VALUE fixtures. Production hosts supply geometry, dates, gates and prices.
        M17Model Plan()
        {
            Assert.True(DockModes.TryResolve(DockModes.Operation.Receive, DockModes.Cargo.TankerMilk,
                DockModes.Dock.Yard, out var yard, out _));
            return new M17Model(M17Model.Plan, new[] {
                Entry.Visit("farm", "Gospodarstwo pod lasem", false),
                Entry.Visit(yard, "Zambrów · przyjęcie mleka", false) }, Send);
        }

        M17Model Bay()
        {
            bool fits = SideBay.CanLoad(new Footprint(0, 0, 0, 4, 16), SideBay.Side.Left,
                new Footprint(0, 0, 0, 2.5, 13), SideBay.Side.Left, true);
            return new M17Model(M17Model.Bay, new[] { Entry.Ramp("west", "Wiata zachodnia", true, fits) }, Send);
        }

        M17Model Stop()
        {
            bool clear = StraightExit.IsClear(new Footprint(0, 0, 0, 2.5, 16), 10, new Footprint[0]);
            var quote = FuelQuote.Calculate(400, 300, 400, 6.25m);
            return new M17Model(M17Model.Stop, new[] {
                Entry.Parking("north", "Dystrybutor północny", clear, false, quote?.CostPln) }, Send);
        }

        M17Model Client()
        {
            var directory = CompanyDirectory.CreateBialystokSample();
            var index = new BackhaulIndex(new[] { ("home", "chlodnia-olszynki", "base", true) });
            Entry Read(string id, string dates)
            {
                Assert.True(directory.TryGetGate("bialystok-industrial-c", id, "1", out var gate));
                return Entry.Branch(id, gate.CompanyName, dates, index.Find(id, "base").Count > 0);
            }
            return new M17Model(M17Model.Client, new[] {
                Read("sklad-leszczyny", "12 maja"), Read("chlodnia-olszynki", "13 i 16 maja") }, Send);
        }

        [TestCase(M17Model.Plan)]
        [TestCase(M17Model.Bay)]
        [TestCase(M17Model.Stop)]
        [TestCase(M17Model.Client)]
        public void EmptyAndFallback(string page)
        {
            foreach (var id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                Assert.NotNull(Resources.Load<VisualTreeAsset>(SkinCatalog.Current.Root + "M17/" + page));
                M17Contract.Create(SkinCatalog.Current, page);
            }
            int requests = 0;
            M17Contract.Create(SkinCatalog.Current, page, path =>
            {
                requests++;
                return path.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(path);
            });
            Assert.AreEqual(2, requests);
            panel = new M17Binder(root, new M17Model(page, new Entry[0], Send));
            root.Query<Button>().ForEach(button => Assert.False(button.enabledSelf));
            Assert.AreEqual("Brak danych", root.Q<Label>(className: "value").text);
        }

        [UnityTest]
        public IEnumerator ActionsAndFocus()
        {
            var opener = new Button { name = "open" };
            root.Add(opener);
            panel = new M17Binder(root, Plan(), opener);
            yield return null;
            Submit("action-dodaj-wizyte");
            yield return null;
            Assert.False(root.Q<Button>("action-dodaj-wizyte").enabledSelf);
            Submit("next");
            yield return null;
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreSame(root.Q<Button>("next"), root.panel.focusController.focusedElement);
            Submit("action-dodaj-wizyte");
            yield return null;
            Submit("action-zapisz-objazd");
            yield return null;
            CollectionAssert.AreEqual(new[] { "farm", "zambrow.dairy.milk-yard" }, sent);
            panel.Dispose();
            yield return null;
            Assert.AreSame(opener, root.panel.focusController.focusedElement);
            panel = new M17Binder(root, Bay());
            yield return null;
            Submit("action-wybierz-stanowisko");
            yield return null;
            Assert.AreEqual("west", sent[0]);
            panel.Dispose();
            panel = new M17Binder(root, Stop());
            yield return null;
            Assert.AreEqual("625,00 zł", root.Q<Label>("data-maksymalny-koszt").text);
            Submit("action-wskaz-stanowisko");
            yield return null;
            Assert.AreEqual("north", sent[0]);
            panel.Dispose();
            panel = new M17Binder(root, Client());
            yield return null;
            Assert.False(root.Q<Button>("action-pokaz-powrot").enabledSelf);
            Submit("action-filtruj");
            yield return null;
            SkinCatalog.Select("dysp", false);
            yield return null;
            Assert.AreEqual("13 i 16 maja", root.Q<Label>("data-daty-wizyt").text);
            Submit("action-pokaz-powrot");
            yield return null;
            Assert.AreEqual("chlodnia-olszynki", sent[0]);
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

                var model = Stop();
                panel = new M17Binder(root, model);
                System.Action sample = () => panel.SetDriving(truck.SpeedKmh > 0);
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
                Debug.Log($"[M17] 500 samples GC.Alloc={samples} km/h={truck.SpeedKmh}");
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M17_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            var pages = new[] { Plan(), Bay(), Stop(), Client() };
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (var page in pages)
                {
                    panel?.Dispose();
                    SkinCatalog.Select(id, false);
                    panel = new M17Binder(root, page);
                    if (page.Page == M17Model.Plan) Submit("action-dodaj-wizyte");
                    var old = RenderTexture.active;
                    RenderTexture.active = layer;
                    GL.Clear(true, true, Color.clear);
                    RenderTexture.active = old;
                    for (int i = 0; i < 10; i++) yield return null;
                    var history = root.Q<ScrollView>(className: "history");
                    if (history != null)
                        Assert.GreaterOrEqual(history.contentViewport.layout.height + 1,
                            history.Q<Label>(className: "value").layout.height);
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
