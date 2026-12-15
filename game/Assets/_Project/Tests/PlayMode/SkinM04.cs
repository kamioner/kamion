using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Controls;
using Game.Gameplay;
using Game.UI.Skins;
using Game.UI.Skins.M04;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM04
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
            host = new GameObject("M04");
            host.SetActive(false);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            root = document.rootVisualElement;
            model = new Model { Draft = HudPrefsData.Defaults, Windows = true };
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

        void Open(string page, VisualElement origin = null)
        {
            binder?.Dispose();
            binder = new Binder(root, page, model, origin);
        }

        void Submit(string name)
        {
            var button = Skin.Require<Button>(root, name);
            Assert.IsTrue(button.enabledInHierarchy, name);
            button.Focus();
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        [UnityTest]
        public IEnumerator ProfilesAndReset()
        {
            HudPrefsData saved = default;
            model.Apply = (data, _) => saved = data;
            Open(Contract.Mirrors);
            yield return null;
            root.Q<SliderInt>("yaw").value = 2;
            Submit("data-profil");
            root.Q<SliderInt>("pitch").value = -3;
            root.Q<SliderInt>("data-rozmiar").value = 25;
            SkinCatalog.Select("list", false);
            yield return null;
            Assert.AreEqual(-3, root.Q<SliderInt>("pitch").value);
            Submit("action-ustaw");
            Assert.AreEqual(1, saved.MirrorYawOut);
            Assert.AreEqual(-1.5f, saved.ReversePitchDown);
            Assert.AreEqual(.5f, saved.MirrorSize);
            Submit("action-resetuj");
            Assert.IsTrue(model.Draft.SameAs(HudPrefsData.Defaults));
            Assert.AreEqual(.5f, saved.MirrorSize);
        }

        [UnityTest]
        public IEnumerator FallbackAndReturn()
        {
            string language = null;
            bool returned = false;
            model.Back = () => returned = true;
            model.ChooseLanguage = id => language = id;
            var origin = new Button();
            root.Add(origin);
            SkinCatalog.Select("list", false);
            Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M04/jezyk"));
            Open(Contract.Language, origin);
            yield return null;
            Submit("action-wybierz");
            Assert.AreEqual("pl", language);
            Submit("action-wroc");
            yield return null;
            Assert.IsTrue(returned);
            Assert.AreSame(origin, root.panel.focusController.focusedElement);
        }

        [UnityTest]
        public IEnumerator CreditsAndEmptyDocument()
        {
            Open(Contract.Credits);
            yield return null;
            yield return null;
            Submit("action-przewin");
            yield return null;
            Assert.Greater(root.Q<ScrollView>().scrollOffset.y, 0);
            SkinCatalog.Select("list", false);
            yield return null;
            yield return null;
            Assert.Greater(root.Q<ScrollView>().scrollOffset.y, 0);
            model.Load = _ => null;
            binder.Rebuild();
            Assert.IsFalse(root.Q<Button>("action-przewin").enabledSelf);
        }

        [UnityTest]
        public IEnumerator PaidOnly()
        {
            string requested = null;
            model.Offers = id => requested = id;
            Open(Contract.Clients);
            Assert.IsFalse(root.Q<Button>("action-pokaz-oferty").enabledSelf);
            // WORKING_VALUE: synthetic ledger, including a delivery awaiting settlement.
            var path = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                var ledger = new DeliveryLedger(path);
                foreach (string id in new[] { "A", "A", "A", "B", "B" })
                    ledger.ConfirmUnload(ledger.Accept(id, 0m), 1m);
                ledger.Accept("B", 0m);
                var history = new PaidClients(ledger.Read(), new Dictionary<string, string> { ["A"] = "A", ["B"] = "B" });
                model.SetClients(history.Clients, r => r.ClientId, r => r.DeliveryCount, id => id);
                binder.Rebuild();
                yield return null;
                Submit("client-B");
                Assert.AreEqual(1, ClientProgress.Remaining(history, "B", Client.Threshold));
                Assert.IsFalse(root.Q<Button>("action-pokaz-oferty").enabledSelf);
                Submit("client-A");
                SkinCatalog.Select("list", false);
                yield return null;
                Assert.AreEqual("A", model.SelectedId);
                Submit("action-pokaz-oferty");
                Assert.AreEqual("A", requested);
            }
            finally { File.Delete(path); }
        }

        [Test]
        public void DrivingLayoutAfterWarmup()
        {
            void Drive()
            {
                for (int i = 0; i < 500; i++)
                {
                    var p = HudPreferences.Current;
                    DesktopHudLayout.Solve(new DesktopHudInput
                    {
                        Width = 1920, Height = 1080, MirrorLeft = true, MirrorRight = true,
                        MirrorAspect = DesktopHudLayout.DefaultMirrorAspect, MirrorWide = p.MirrorWide,
                        MirrorSize = p.MirrorSize, MirrorDrop = p.MirrorDrop, MirrorInset = p.MirrorInset
                    }, out _);
                }
            }
            GcAllocCounter.AssertZero(Drive, Drive);
        }

        [UnityTest]
        public IEnumerator Views()
        {
            var dir = System.Environment.GetEnvironmentVariable("KAMION_M04_CAPTURE");
            model.ChooseLanguage = _ => { };
            model.Offers = _ => { };
            // WORKING_VALUE: preview of locked and unlocked clients.
            model.Clients = new[] { new Client("A", "Magazyn północny", 3), new Client("B", "Skład drewna", 2) };
            foreach (var skin in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(skin, false);
                foreach (var page in new[] { Contract.Mirrors, Contract.Credits, Contract.Language, Contract.Clients })
                {
                    Open(page);
                    for (int i = 0; i < 8; i++) yield return null;
                    Assert.LessOrEqual(root.Q<Button>("action-wroc").worldBound.yMax, 1080);
                    if (string.IsNullOrEmpty(dir)) continue;
                    var before = RenderTexture.active;
                    var image = new Texture2D(layer.width, layer.height, TextureFormat.RGBA32, false);
                    try
                    {
                        RenderTexture.active = layer;
                        image.ReadPixels(new Rect(0, 0, layer.width, layer.height), 0, 0);
                        image.Apply();
                        File.WriteAllBytes(Path.Combine(dir, skin + "-" + page + ".png"), image.EncodeToPNG());
                    }
                    finally { RenderTexture.active = before; Object.Destroy(image); }
                }
            }
        }
    }
}
