using Game.Gameplay.Traffic;
using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.Rendering;
using Game.Core;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.UI.Skins;
using Game.UI.Skins.M09;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM09
    {
        GameObject owner;
        PanelSettings settings;
        VisualElement root;
        string original;
        Binder panel;
        int closed;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M09");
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

        void Open(Model data, Page page)
        {
            panel?.Dispose();
            panel = new Binder(root, data, page, () => closed++);
        }

        void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            var button = root.Q<Button>(name);
            evt.target = button;
            button.SendEvent(evt);
        }

        // WORKING_VALUE fixtures for tests and previews only.
        static Model Sample()
        {
            var data = new Model(new TouchSteeringWheel(), new TouchControls());
            data.Sample(new CabDisplayState { Gear = 4 });
            data.Traffic(3, "Wjazd na parking", "Przez obwodnicę", () => { }, () => { });
            data.Stop("Zatoka 2", System.TimeSpan.FromMinutes(15), () => { }, null);
            data.Training("ΔE 320 J   •   maks. 42 °C", "Bez naruszeń", () => { });
            return data;
        }

        [Test]
        public void EmptyAndMissingList()
        {
            SkinCatalog.Select("list", false);
            foreach (Page page in System.Enum.GetValues(typeof(Page)))
            {
                Open(new Model(), page);
                Assert.AreEqual("Brak danych", root.Q<Label>("status").text);
                root.Query<Button>().ForEach(b => Assert.AreEqual(b.name == "back", b.enabledSelf));
                Assert.NotNull(Contract.Create(SkinCatalog.Current, page,
                    p => p.StartsWith("Skins/list/") ? null : Resources.Load<VisualTreeAsset>(p)));
                Assert.Throws<System.FormatException>(() => Contract.Create(SkinCatalog.Current, page, _ => null));
            }
        }

        [UnityTest]
        public IEnumerator CommandsAndReturn()
        {
            var data = Sample();
            var traffic = new FollowingController(5, 10, 10);
            var bay = new BayQueue(20, 4, 1);
            traffic[0].WantsExit = true;
            bay.Resolve(new[] { (traffic[0], 2.5) });
            int calls = 0;
            data.Traffic(traffic.Count, bay.Occupant != null ? "Zajęty wjazd" : null, "Objazd",
                () => calls++, () => calls += 2);
            Open(data, Page.Traffic);
            yield return null;
            Submit("action-czekaj");
            Submit("action-zmien-trase");
            Assert.AreEqual(3, calls);
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreSame(root.Q<Button>("action-zmien-trase"), root.panel.focusController.focusedElement);
            Assert.AreEqual("Zajęty wjazd", root.Q<Label>("data-zator").text);
            Submit("back");
            Assert.AreEqual(1, closed);
            Open(data, Page.Traffic);
            yield return null;
            Assert.AreSame(root.Q<Button>("action-zmien-trase"), root.panel.focusController.focusedElement);

            data.Stop(TruckBayFit.Fits(20, 4, 16, 2.5, 1) ? "Zatoka" : null,
                System.TimeSpan.Zero, () => calls += 4, null);
            Open(data, Page.Rest);
            Submit("action-odpocznij");
            Assert.False(root.Q<Button>("action-wznow").enabledSelf);
            data.Rest = null;
            data.Resume = () => calls += 8;
            panel.Refresh();
            Submit("action-wznow");
            var attempt = new ReverseTrace.Attempt();
            var trial = new ClutchExercise.Trial();
            data.Training(trial.Total.ToString(), attempt.Result, () => { attempt.Reset(); calls += 16; });
            Open(data, Page.Training);
            Submit("action-powtorz");
            Assert.AreEqual(31, calls);
        }

        [UnityTest]
        public IEnumerator PressAndRelease()
        {
            var data = Sample();
            Open(data, Page.Phone);
            yield return null;
            foreach (var name in new[] { "action-dotknij", "action-przytrzymaj", "action-hamulec" })
            {
                var b = root.Q<Button>(name);
                var input = new Event { type = EventType.MouseDown, mousePosition = b.worldBound.center };
                using (var e = PointerDownEvent.GetPooled(input)) { e.target = b; b.SendEvent(e); }
                Assert.IsTrue(data.Wheel.Held || data.Pedals.ThrottleRaw > 0 || data.Pedals.BrakeRaw > 0);
                input.type = EventType.MouseUp;
                using (var e = PointerUpEvent.GetPooled(input)) { e.target = b; b.SendEvent(e); }
                Assert.IsFalse(data.Wheel.Held);
                Assert.AreEqual(0, data.Pedals.ThrottleRaw + data.Pedals.BrakeRaw);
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

                var model = Sample(); Open(model, Page.Phone);
                var cab = new CabDisplaySource();
                var state = new CabDisplayState();
                double time = 0;
                System.Action sample = () =>
                {
                    cab.Sample(truck.Model, trailer.Model, truck.Coupled, null, truck.transform, null, time, ref state);
                    model.Sample(state); panel.Refresh();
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
                Debug.Log($"[M09] 500 samples GC.Alloc={samples} km/h={state.SpeedKmh}");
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
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M09_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var layer = RenderTexture.GetTemporary(2400, 1080, 24, RenderTextureFormat.ARGB32);
            settings.targetTexture = layer;
            var data = Sample();
            try
            {
                foreach (var id in new[] { "dysp", "list" })
                foreach (Page page in System.Enum.GetValues(typeof(Page)))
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

