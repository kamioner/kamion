using System.IO;
using System.Collections;
using Game.Core;
using Game.Core.Settings;
using Game.UI.Skins;
using Game.UI.Skins.M02;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM02
    {
        static DriveCheckpoint Sample() => new DriveCheckpoint
        {
            version = DriveCheckpoint.CurrentVersion, regionId = "Plac", roadId = "Brama", tripId = "Szkolenie"
        };

        [Test]
        public void EmptyAndInheritedTemplates()
        {
            Assert.IsNull(Resources.Load<VisualTreeAsset>("Skins/list/M02/pierwsza-jazda"));
            foreach (var model in new[] {
                CourseModel.Save(null, null, null, false, null),
                CourseModel.Load(null, null, null, null),
                CourseModel.LessonText(null, null, null, null),
                CourseModel.Graphics(null, null, null) })
            {
                Assert.IsFalse(model.Ready || model.SecondaryReady);
                foreach (var skin in SkinCatalog.Items)
                {
                    var view = CoursePanel.Create(skin, model);
                    Assert.AreEqual("—", view.Q<Label>("data-" + model.Fields[0]).text);
                }
            }
        }

        [Test]
        public void CourseActions()
        {
            int calls = 0;
            var point = Sample();
            bool Record() { calls++; return true; }
            var save = CourseModel.Save(point, null, null, false, (p, replace) => !replace && Record());
            save.Press(false);
            save.Press(false);
            Assert.AreEqual(1, calls);
            var missing = CourseModel.Load(point, _ => false, _ => Record(), Record);
            missing.Press(false);
            Assert.AreEqual(1, calls);
            missing.Press(true);
            Assert.AreEqual(2, calls);
            CourseModel.Load(point, _ => true, p => p == point && Record(), null).Press(false);
            CourseModel.LessonText("Rusz", "Gaz", Record, null).Press(false);
            CourseModel.LessonText("Rusz", "Gaz", null, Record).Press(true);
            Assert.AreEqual(5, calls);
        }

        [Test]
        public void TimeoutManualAndClose()
        {
            int restores = 0;
            var model = CourseModel.Graphics(new PcSettingsData(), "PC", () => () => restores++);
            model.Press(false);
            model.Tick(DisplayConfirmTimer.DefaultSeconds);
            Assert.AreEqual(1, restores);
            model.Press(false);
            model.Press(true);
            Assert.AreEqual(2, restores);
            using (new CoursePanel(new VisualElement(), model, null)) model.Press(false);
            Assert.AreEqual(3, restores);

        }

        [Test]
        public void DrivingReadoutWithIdlePanel()
        {
            var hud = new HudReadout();
            var model = CourseModel.LessonText("Rusz", "Gaz", () => true, null);
            using var panel = new CoursePanel(new VisualElement(), model, null);
            System.Action update = () =>
            {
                for (int i = 0; i < 500; i++)
                {
                    hud.SetSpeed(i % 90);
                    hud.SetGear((i & 1) == 0 ? "R" : "N");
                    panel.Tick(Time.unscaledDeltaTime);
                }
            };
            GcAllocCounter.AssertZero(update, update);
        }
        // Feed unmodified High chase-hud captures from visual-qa to the actual Toolkit panel.
        [UnityTest]
        public IEnumerator HighOverlays()
        {
            var dir = System.Environment.GetEnvironmentVariable("KAMION_M02_CAPTURE");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("KAMION_M02_CAPTURE");
            string original = SkinCatalog.Current.Info.id;
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            var go = new GameObject("M02 capture");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            var scene = new Texture2D(2, 2);
            var frame = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var target = RenderTexture.GetTemporary(frame.width, frame.height, 24);
            settings.targetTexture = target;
            document.panelSettings = settings;
            try
            {
                go.SetActive(true);
                var root = document.rootVisualElement;
                root.style.flexGrow = 1;
                foreach (string weather in new[] { "clear", "overcast" })
                {
                    Assert.IsTrue(scene.LoadImage(File.ReadAllBytes(Path.Combine(dir, weather, "chase-hud.png"))));
                    Assert.AreEqual(frame.width, scene.width);
                    Assert.AreEqual(frame.height, scene.height);
                    root.style.backgroundImage = scene;
                    foreach (string id in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(id, false);
                        foreach (var m in new[] {
                            CourseModel.Save(Sample(), "Próba", "Ciągnik z naczepą", true, (_, _) => true),
                            CourseModel.Load(Sample(), _ => false, _ => true, () => true),
                            CourseModel.LessonText("Zatrzymaj zestaw przed bramą", "Hamulec", () => true, () => true),
                            CourseModel.Graphics(new PcSettingsData { graphicsTier = "high" },
                                Screen.mainWindowDisplayInfo.name, () => () => {}) })
                        {
                            using var panel = new CoursePanel(root, m, null);
                            for (int i = 0; i < 12; i++) yield return null;
                            Assert.Greater(root.Q<Button>("back").worldBound.width, 0);
                            var previous = RenderTexture.active;
                            try
                            {
                                RenderTexture.active = target;
                                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                                frame.Apply();
                            }
                            finally { RenderTexture.active = previous; }
                            File.WriteAllBytes(Path.Combine(dir, $"{weather}-{id}-{m.View}.png"), frame.EncodeToPNG());
                        }
                    }
                }
            }
            finally
            {
                SkinCatalog.Select(original, false);
                go.SetActive(false);
                settings.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(go);
                Object.Destroy(settings);
                Object.Destroy(frame);
                Object.Destroy(scene);
            }
        }
        static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        [UnityTest]
        public IEnumerator ConfirmSurvivesSwitchAndReturnsFocus()
        {
            string original = SkinCatalog.Current.Info.id;
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            var go = new GameObject("M02");
            try
            {
                SkinCatalog.Select("dysp", false);
                var document = go.AddComponent<UIDocument>();
                document.panelSettings = settings;
                var root = document.rootVisualElement;
                var opener = new Button();
                root.Add(opener);
                yield return null;
                opener.Focus();
                int writes = 0;
                var model = CourseModel.Save(Sample(), null, null, true, (p, overwrite) =>
                {
                    Assert.IsTrue(overwrite);
                    writes++;
                    return true;
                });
                using var panel = new CoursePanel(root, model, null);
                yield return null;
                Submit(root.Q<Button>("action-zapisz"));
                yield return null;
                Assert.AreEqual(0, writes);
                SkinCatalog.Select("list", false);
                yield return null;
                var confirm = root.Q<Button>("action-potwierdz-nadpisanie");
                Assert.AreSame(confirm, root.panel.focusController.focusedElement);
                Submit(confirm);
                yield return null;
                Assert.AreEqual(1, writes);
                Submit(root.Q<Button>("back"));
                yield return null;
                Assert.AreSame(opener, root.panel.focusController.focusedElement);
            }
            finally
            {
                SkinCatalog.Select(original, false);
                Object.Destroy(go);
                Object.Destroy(settings);
            }
        }
    }
}
