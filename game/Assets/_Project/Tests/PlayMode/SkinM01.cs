using System.Collections;
using System.IO;
using Game.Gameplay;
using Game.UI;
using Game.UI.Skins;
using Game.UI.Skins.M01;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM01
    {
        string original, saved;
        GameObject host;
        PanelSettings panel;
        VisualElement root;
        MenuBinder binder;

        [SetUp]
        public void Open()
        {
            original = SkinCatalog.Current.Info.id;
            saved = PlayerPrefs.HasKey(BootMenu.PrefRegion) ? PlayerPrefs.GetString(BootMenu.PrefRegion) : null;
            SkinCatalog.Select("dysp", false);
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            host = new GameObject("M01 test");
            host.SetActive(false);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            root = document.rootVisualElement;
        }

        [TearDown]
        public void Close()
        {
            binder?.Dispose();
            SkinCatalog.Select(original, false);
            if (saved == null) PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
            else PlayerPrefs.SetString(BootMenu.PrefRegion, saved);
            PlayerPrefs.Save();
            Object.Destroy(host);
            Object.Destroy(panel);
        }

        Button Action(string id) => Skin.Require<Button>(root, "action-" + id);

        void Press(string id)
        {
            var button = Action(id);
            Assert.IsTrue(button.enabledInHierarchy, id);
            button.Focus();
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [Test]
        public void EmptyAndUnavailable()
        {
            binder = new MenuBinder(root, new MenuModel(StartMenuOptions.Load()));
            Assert.IsFalse(Action("wznow").enabledSelf);
            Press("region");
            Assert.IsFalse(Action("jedz").enabledSelf);
            Assert.IsFalse(Action("zmien-grupe").enabledSelf);
            Press("wroc");
            Press("profile");
            Assert.IsFalse(Action("wybierz").enabledSelf);
            Press("dodaj");
            Assert.IsFalse(Action("utworz").enabledSelf);
        }

        [UnityTest]
        public IEnumerator ReturnFocusDraftAndFallback()
        {
            string created = null, selected = null;
            var model = new MenuModel(StartMenuOptions.Load(), careers: new[]
            {
                new Career("a", "A", "", ""), new Career("b", "B", "", "")
            })
            {
                CreateCareer = (driver, company) => { created = driver + "/" + company; return null; },
                SelectCareer = id => selected = id
            };
            binder = new MenuBinder(root, model);
            yield return null;
            Press("profile");
            Press("nastepny");
            Press("dodaj");
            root.Q<TextField>("data-kierowca").value = " Ela ";
            root.Q<TextField>("data-nazwa-jednej-firmy").value = " ";
            Assert.IsFalse(Action("utworz").enabledSelf);
            root.Q<TextField>("data-nazwa-jednej-firmy").value = "Zakręt";
            Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M01/nowy-profil"));
            SkinCatalog.Select("list", false);
            Assert.AreEqual("Zakręt", root.Q<TextField>("data-nazwa-jednej-firmy").value);
            Press("utworz");
            Assert.AreEqual("Ela/Zakręt", created);
            yield return null;
            Assert.AreSame(Action("dodaj"), root.panel.focusController.focusedElement);
            Press("dodaj");
            Assert.AreEqual("", root.Q<TextField>("data-kierowca").value);
            Press("anuluj");
            Press("wybierz");
            Assert.AreEqual("b", selected);
            Assert.AreEqual("B", root.Q<Label>("data-profil").text);
        }

        [Test]
        public void StartsGroupsAndTransit()
        {
            int calls = 0;
            var model = new MenuModel(StartMenuOptions.Load(), new[]
            {
                new BootRegionChoice("a", "A", "", true, () => calls++, "Północ"),
                new BootRegionChoice("b", "B", "", true, () => calls++, "Północ", true),
                new BootRegionChoice("c", "C", "", false, null, "Południe")
            })
            {
                Resume = () => calls++, Settings = () => calls += 2,
                Yard = () => calls += 4, Quit = () => calls += 8
            };
            binder = new MenuBinder(root, model);
            foreach (string id in new[] { "wznow", "opcje", "plac", "wyjdz" }) Press(id);
            Assert.AreEqual(15, calls);
            Press("region");
            Press("nastepny");
            Assert.IsFalse(Action("jedz").enabledSelf);
            model.Drive();
            Press("zmien-grupe");
            Assert.IsFalse(Action("jedz").enabledSelf);
            SkinCatalog.Select("list", false);
            Assert.AreEqual("Południe", root.Q<Label>("data-grupa").text);
            Press("zmien-grupe");
            Assert.AreEqual(1, model.RegionIndex);
            Press("nastepny");
            Press("jedz");
            Assert.AreEqual(16, calls);
            Assert.AreEqual("a", PlayerPrefs.GetString(BootMenu.PrefRegion));
        }

        [UnityTest]
        public IEnumerator DriveAfterMenuClosed()
        {
            binder = new MenuBinder(root, new MenuModel(StartMenuOptions.Load()));
            binder.Dispose();
            yield return SceneManager.LoadSceneAsync("DrivingLab");
            var body = Object.FindAnyObjectByType<VehicleBody>();
            Object.FindAnyObjectByType<DrivingLabBootstrap>().StartAutopilot("circle50", "40");
            yield return new WaitForSeconds(15);
            Assert.Greater(body.SpeedKmh, 0);
            using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(
                Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 120);
            Assert.IsTrue(recorder.Valid);
            for (int i = 0; i < 120; i++) yield return null;
            recorder.Stop();
            var samples = recorder.ToArray();
            Assert.IsNotEmpty(samples);
            long total = 0;
            foreach (var sample in samples) total += sample.Value;
            Debug.Log($"M01 DrivingLab {body.SpeedKmh:F1} km/h, GC {total} B / {samples.Length} frames");
        }

        [UnityTest]
        public IEnumerator PanelsOverHighFrames()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M01_CAPTURE");
            if (string.IsNullOrEmpty(dir)) yield break;
            var target = RenderTexture.GetTemporary(1920, 1080, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            var scene = new Texture2D(2, 2);
            try
            {
                panel.targetTexture = target;
                var model = new MenuModel(StartMenuOptions.Load(), new[]
                {
                    new BootRegionChoice("lab", "Plac manewrowy", "Jazda próbna", true, () => {}, "Podlasie")
                }, new[] { new Career("demo", "Przewozy nad Biebrzą", "—", "—") }, "demo")
                {
                    Resume = () => {}, Settings = () => {}, Quit = () => {}, Yard = () => {},
                    SelectCareer = _ => {}, CreateCareer = (_, _) => null,
                    Driver = "Ela", Company = "Przewozy nad Biebrzą"
                };
                binder = new MenuBinder(root, model);
                foreach (string weather in new[] { "clear", "overcast" })
                {
                    string path = Path.Combine(dir, "po-" + weather, "chase.png");
                    Assert.IsTrue(scene.LoadImage(File.ReadAllBytes(path)));
                    root.style.backgroundImage = new StyleBackground(scene);
                    foreach (string skin in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(skin, false);
                        foreach (Page page in System.Enum.GetValues(typeof(Page)))
                        {
                            binder.Show(page);
                            for (int i = 0; i < 10; i++) yield return null;
                            var old = RenderTexture.active;
                            try
                            {
                                RenderTexture.active = target;
                                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                                image.Apply();
                            }
                            finally { RenderTexture.active = old; }
                            File.WriteAllBytes(Path.Combine(dir, $"{skin}-{page}-{weather}.png"), image.EncodeToPNG());
                        }
                    }
                }
            }
            finally
            {
                panel.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
                Object.Destroy(scene);
            }
        }
    }
}
