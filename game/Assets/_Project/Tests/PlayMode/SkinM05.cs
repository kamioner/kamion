using System;
using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.UI.Skins;
using Game.UI.Skins.M05;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class SkinM05
    {
        GameObject owner;
        PanelSettings settings;
        string original;
        VisualElement host;

        [SetUp]
        public void Setup()
        {
            original = SkinCatalog.Current.Info.id;
            SkinCatalog.Select("dysp", false);
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            owner = new GameObject("M05");
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = settings;
            host = document.rootVisualElement;
        }

        [TearDown]
        public void Cleanup()
        {
            SkinCatalog.Select(original, false);
            Object.Destroy(owner);
            Object.Destroy(settings);
        }

        void Click(string name)
        {
            var button = host.Q<Button>(name);
            Assert.IsTrue(button.enabledInHierarchy, name);
            button.Focus();
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [Test]
        public void EmptyAndFallback()
        {
            Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M05/raport-dnia"));
            foreach (Page page in Enum.GetValues(typeof(Page)))
            {
                SkinCatalog.Select("dysp", false);
                using var view = new LogbookView(host, new Logbook(), page);
                SkinCatalog.Select("list", false);
                foreach (var b in host.Query<Button>().ToList())
                    if (b.name.StartsWith("action-") && b.name != "action-filtruj")
                        Assert.IsFalse(b.enabledSelf, b.name);
                Assert.NotNull(host.Q<Button>("back"));
            }
        }

        [UnityTest]
        public IEnumerator CommandsAndReturn()
        {
            int stops = 0, removed = 0, comparisons = 0, day = -1;
            var model = new Logbook { AddStop = () => stops++, RemoveTarget = () => removed++,
                Compare = () => comparisons++, Details = value => day = value };
            using (new LogbookView(host, model, Page.Map))
            {
                yield return null;
                Click("action-dodaj-postoj");
                Click("action-usun-cel");
                Click("action-porownaj");
                Assert.AreEqual((1, 1, 1), (stops, removed, comparisons));
            }
            var close = CashReconciliation.Audit(3, 10m, new[] { 12m },
                Array.Empty<CashReconciliation.CashEvent>())[0];
            model.SetDay(close.SimulationDay, close.ObservedClosingPln);
            using (new LogbookView(host, model, Page.Day))
            {
                SkinCatalog.Select("list", false);
                StringAssert.Contains("12", host.Q<Label>("data-saldo-o-00-00").text);
                Click("action-otworz-szczegoly");
                Assert.AreEqual(3, day);
            }
            model.Periods.Add(new Logbook.Period { Name = "A" });
            model.Periods.Add(new Logbook.Period { Name = "B" });
            using (new LogbookView(host, model, Page.Finance))
            {
                yield return null;
                Click("action-zmien-okres");
                SkinCatalog.Select("dysp", false);
                Assert.AreEqual("B", host.Q<Label>("period").text);
            }
            using (new LogbookView(host, model, Page.Finance))
            {
                yield return null;
                Assert.AreSame(host.Q<Button>("action-zmien-okres"), host.panel.focusController.focusedElement);
            }
        }

        [UnityTest]
        public IEnumerator FilterAndOpenLedger()
        {
            string file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString());
            try
            {
                var ledger = new DeliveryLedger(file);
                ledger.Accept("pending", 0);
                var a = ledger.Accept("A", 0);
                var b = ledger.Accept("B", 0);
                ledger.ConfirmUnload(a, 10m);
                ledger.ConfirmUnload(b, 20m);
                var snapshot = ledger.Read();
                Guid opened = Guid.Empty;
                var model = new Logbook { Open = id => opened = id };
                model.ReadLedger(snapshot.Balance, snapshot.Deliveries, x => x.Id, x => x.DefinitionId,
                    x => x.Payment, x => x.Id == b ? "Magazyn" : "Skład");
                Assert.AreEqual(30m, model.Periods[0].Income);
                Assert.AreEqual(2, model.Receipts.Count);
                using var view = new LogbookView(host, model, Page.History);
                yield return null;
                Click("receipt-" + b);
                SkinCatalog.Select("list", false);
                Assert.AreEqual(b, model.Selected);
                host.Q<TextField>("query").value = "magazyn";
                Click("action-filtruj");
                Assert.IsNull(host.Q<Button>("receipt-" + a));
                Click("action-otworz");
                Assert.AreEqual(b, opened);
            }
            finally
            {
                File.Delete(file);
                File.Delete(file + ".lock");
            }
        }
        Game.UI.Navigation.NavigationService Route()
        {
            // Same two surveyed test points as NavHudTests.
            var nav = Game.UI.Navigation.NavigationService.Install(owner, null, null, null, "bialystok-industrial-c");
            Assert.IsTrue(nav.Ready);
            nav.SetPoseForTest(new Vector2(-1.7f, -897.8f), 270f, 0f);
            Assert.IsTrue(nav.SetPin(new Vector2(-172f, -298f)));
            Assert.AreEqual(Game.Core.Navigation.PlanStatus.Ok, nav.PlanToPin());
            return nav;
        }

        [Test]
        public void DrivingAfterClosingMap()
        {
            var nav = Route();
            using (new LogbookView(host, new Logbook { Navigation = nav }, Page.Map))
                Assert.IsTrue(host.Q<Button>("action-usun-cel").enabledSelf);
            var path = nav.Path;
            Action drive = () =>
            {
                for (int i = 0; i < 500; i++)
                    nav.StepForTest(path.Points[i % path.Count], 270f, 8f, 0.033f);
            };
            drive();
            int samples = GcAllocCounter.Count(drive);
            Debug.Log($"M05 500 steps after warmup GC.Alloc={samples}");
            Assert.Zero(samples);
        }

        [UnityTest]
        public IEnumerator CaptureOverHigh()
        {
            string dir = Environment.GetEnvironmentVariable("KAMION_M05_CAPTURE");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("KAMION_M05_CAPTURE");
            var nav = Route();
            var map = Game.UI.Navigation.FullMapView.Create(nav);
            try
            {
                map.OverrideScreen(new Vector2(1920, 1080), new Rect(0, 0, 1920, 1080), 96);
                map.Open();
                map.DrawNow();
                yield return CapturePages(new Logbook { Navigation = nav, MapTexture = map.MapCanvas.Texture }, dir);
            }
            finally
            {
                map.Close();
                Object.Destroy(map.gameObject);
            }
        }

        IEnumerator CapturePages(Logbook model, string dir)
        {
            // Synthetic fixtures, never persisted to the player profile.
            model.SetDay(3, 1200m);
            model.Periods.Add(new Logbook.Period { Name = "Dzień 3", Balance = 1200m, Income = 340m, Fuel = 90m });
            model.Periods.Add(new Logbook.Period { Name = "Cała historia" });
            model.Receipts.Add(new Logbook.Receipt { Id = Guid.NewGuid(), Definition = "Dostawa palet",
                Recipient = "Magazyn w Białymstoku", Payment = 340m });
            var backdrop = new Image { scaleMode = ScaleMode.StretchToFill };
            backdrop.style.position = Position.Absolute;
            backdrop.style.width = Length.Percent(100);
            backdrop.style.height = Length.Percent(100);
            host.Add(backdrop);
            foreach (string weather in new[] { "clear", "overcast" })
            {
                var scene = new Texture2D(2, 2);
                Assert.IsTrue(scene.LoadImage(File.ReadAllBytes(Path.Combine(dir, "po-" + weather, "chase-hud.png"))));
                backdrop.image = scene;
                var frame = RenderTexture.GetTemporary(scene.width, scene.height, 24);
                settings.targetTexture = frame;
                try
                {
                    foreach (string id in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(id, false);
                        foreach (Page page in Enum.GetValues(typeof(Page)))
                        {
                            using var view = new LogbookView(host, model, page);
                            for (int i = 0; i < 12; i++) yield return null;
                            var prev = RenderTexture.active;
                            RenderTexture.active = frame;
                            var image = new Texture2D(frame.width, frame.height, TextureFormat.RGB24, false);
                            image.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                            RenderTexture.active = prev;
                            image.Apply();
                            File.WriteAllBytes(Path.Combine(dir, $"{id}-{page}-{weather}.png"), image.EncodeToPNG());
                            Object.Destroy(image);
                        }
                    }
                }
                finally
                {
                    settings.targetTexture = null;
                    RenderTexture.ReleaseTemporary(frame);
                    Object.Destroy(scene);
                }
            }
        }
    }
}
