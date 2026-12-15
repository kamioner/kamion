using System.Collections;
using System.Linq;
using Game.Controls;
using Game.Core.Settings;
using Game.UI.Skins;
using Game.UI.Skins.M03;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class SkinM03
    {
        // Opt-in preview. The backplate is a High PC visual-qa frame from this checkout.
        [UnityTest]
        public IEnumerator PreviewOnDrivingLab()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAMION_M03_PREVIEW");
            if (string.IsNullOrEmpty(dir)) yield break;
            string original = SkinCatalog.Current.Info.id;
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            var target = RenderTexture.GetTemporary(1920, 1080, 24);
            panel.targetTexture = target;
            var go = new GameObject("M03Preview");
            var background = new Texture2D(2, 2);
            var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            using var actions = new DrivingActions();
            try
            {
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                yield return null;
                var host = doc.rootVisualElement;
                var model = new M03Model
                {
                    Audio = new PcVolumeSettings(),
                    Camera = ControlSettings.Defaults(),
                    Bindings = new InputBindingsStore { Tuning = new PadUserTuning { StickExponent = PadUserTuning.ExponentMin } },
                    Actions = actions
                };
                foreach (var weather in new[] { "clear", "overcast" })
                {
                    Assert.True(background.LoadImage(System.IO.File.ReadAllBytes($"{dir}/przed-{weather}/chase-hud.png")));
                    host.style.backgroundImage = new StyleBackground(background);
                    host.MarkDirtyRepaint();
                    foreach (var skin in new[] { "dysp", "list" })
                    {
                        SkinCatalog.Select(skin, false);
                        foreach (var page in new[] { "dzwiek", "sterowanie", "przypisania", "kierownica" })
                        {
                            using var binder = new M03Binder(host, model, page, null);
                            for (int i = 0; i < 12; i++) yield return null;
                            var old = RenderTexture.active;
                            try
                            {
                                RenderTexture.active = target;
                                shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                                shot.Apply();
                            }
                            finally { RenderTexture.active = old; }
                            System.IO.File.WriteAllBytes($"{dir}/{skin}-{page}-{weather}.png", shot.EncodeToPNG());
                        }
                    }
                }
            }
            finally
            {
                SkinCatalog.Select(original, false);
                go.SetActive(false);
                panel.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(background);
                Object.Destroy(shot);
                Object.Destroy(go);
                Object.Destroy(panel);
            }
        }

        [TestCase("dzwiek", "action-reguluj")]
        [TestCase("sterowanie", "action-zmien-czulosc")]
        [TestCase("przypisania", "action-przypisz")]
        [TestCase("kierownica", "action-testuj-na-postoju")]
        public void ContractFallbackAndEmpty(string page, string action)
        {
            foreach (var skin in SkinCatalog.Items)
                M03Contract.Create(skin, page);
            var list = SkinCatalog.Items.Single(x => x.Info.id == "list");
            var fallback = M03Contract.Create(list, page, path =>
                path.StartsWith(list.Root) ? null : Resources.Load<VisualTreeAsset>(path));
            Assert.IsNotNull(fallback.Q<Button>(action));
            fallback.Add(new Label { name = action });
            Assert.Throws<System.FormatException>(() => M03Contract.Validate(fallback, page));
            var host = new VisualElement();
            using (new M03Binder(host, new M03Model(), page, null))
            {
                Assert.False(host.Q<Button>(action).enabledSelf);
                Assert.True(host.Q<Button>("back").enabledSelf);
            }
            Assert.Zero(host.childCount);
        }

        [Test]
        public void PendingSettingsAndMissingWheel()
        {
            int changes = 0;
            var model = new M03Model
            {
                Audio = new PcVolumeSettings { master = .6f },
                Camera = ControlSettings.Defaults(),
                Bindings = new InputBindingsStore(),
                AudioChanged = () => changes++,
                ControlsChanged = () => changes++
            };
            model.Mix(false, .25f, .5f, .75f);
            Assert.False(model.Audio.gpsVoice);
            Assert.AreEqual(.25f, model.Audio.ui);
            Assert.AreEqual(.5f, model.Audio.engine);
            Assert.AreEqual(.75f, model.Audio.ambient);
            model.Mute();
            Assert.Zero(model.Audio.master);
            model.Mute();
            Assert.AreEqual(.6f, model.Audio.master);
            model.Tune(float.MaxValue, 0);
            Assert.AreEqual(ControlSettings.LookMax, model.Camera.lookSensitivity);
            Assert.AreEqual(PadUserTuning.ExponentMin, model.Bindings.Tuning.StickExponent);
            Assert.AreEqual(4, changes);
            model.TestWheel();
            Assert.AreEqual("Podłącz kierownicę", model.Sample);
        }

        [Test]
        public void CancelWithoutSaving()
        {
            using var actions = new DrivingActions();
            using var model = new M03Model { Actions = actions, BindingsChanged = () => Assert.Fail() };
            StringAssert.DoesNotContain("negative", model.Target);
            model.Move(1);
            Assert.AreEqual(1, model.Index);
            model.Listen();
            Assert.True(model.Listening);
            model.SelectDevice(true);
            Assert.False(model.Pad);
            model.Cancel();
            Assert.False(model.Listening);
            Assert.False(actions.HasOverrides());
        }

        [UnityTest]
        public IEnumerator LiveSwitchAndReturn()
        {
            var original = SkinCatalog.Current.Info.id;
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            var go = new GameObject("M03");
            try
            {
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                yield return null;
                var host = doc.rootVisualElement;
                var opener = new Button();
                host.Add(opener);
                SkinCatalog.Select("dysp", false);
                var model = new M03Model { Audio = new PcVolumeSettings() };
                using var binder = new M03Binder(host, model, "dzwiek", null, opener);
                yield return null;
                host.Q<Slider>("data-ui").value = .25f;
                host.Q<Button>("action-reguluj").Focus();
                SkinCatalog.Select("list", false);
                yield return null;
                yield return null;
                Assert.AreEqual(.25f, host.Q<Slider>("data-ui").value);
                Assert.AreEqual(1f, model.Audio.ui);
                Assert.AreSame(host.Q<Button>("action-reguluj"), host.panel.focusController.focusedElement);
                binder.Close();
                Assert.AreSame(opener, host.panel.focusController.focusedElement);
            }
            finally
            {
                SkinCatalog.Select(original, false);
                Object.Destroy(go);
                Object.Destroy(panel);
            }
        }
    }
}
