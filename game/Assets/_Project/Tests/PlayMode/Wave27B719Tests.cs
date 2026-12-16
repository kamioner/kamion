using System.Collections;
using System.IO;
using System.Linq;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public class Wave27B719Tests
    {
        [TestCase("dysp")]
        [TestCase("list")]
        public void RolesFollowSelectionWithoutAccepting(string id)
        {
            var skin = SkinCatalog.Items.Single(s => s.Info.id == id);
            var view = skin.Create("Offers");
            var model = new DispatchModel();
            model.Sync(new[] { "A", "B" }, null, "A", "", _ => Assert.Fail("Akceptacja"));
            model.Select("B");
            Wave27RouteRoles.Bind(view, skin, "A", model.Selected);
            var active = view.Q<Label>("active-route");
            var preview = view.Q<Label>("offer-preview");
            Assert.AreEqual("Aktywny kurs · A", active.text);
            Assert.AreEqual("Podgląd oferty · B", preview.text);
            Assert.AreEqual(DisplayStyle.Flex, preview.style.display.value);
            Assert.AreEqual(skin.Ink, active.style.color.value);
            Assert.AreEqual(skin.Accent, preview.style.color.value);
            model.Select(null);
            Wave27RouteRoles.Bind(view, skin, "A", model.Selected);
            Assert.AreEqual("Aktywny kurs · A", active.text);
            Assert.AreEqual(DisplayStyle.None, preview.style.display.value);
            Assert.IsEmpty(preview.text);
            model.Select("A");
            Wave27RouteRoles.Bind(view, skin, "A", model.Selected);
            Assert.AreEqual("Podgląd oferty · A (aktywny kurs)", preview.text);
            Assert.IsFalse(model.CanConfirm);
            Wave27RouteRoles.Bind(view, skin, null, "B");
            Assert.AreEqual("Brak aktywnego kursu", active.text);
            Assert.AreEqual("Podgląd oferty · B", preview.text);
            Wave27RouteRoles.Bind(view, skin, null, null);
            Assert.AreEqual(DisplayStyle.None, preview.style.display.value);
            Assert.AreEqual(1, view.Query<Label>("active-route").ToList().Count);
        }

        [UnityTest]
        public IEnumerator RecreateOffersWithSameSelection()
        {
            // WORKING_VALUE: synthetic IDs and reference panel dimensions for the probe.
            var model = new DispatchModel();
            model.Sync(new[] { "A", "B" }, null, "A", "", _ => Assert.Fail("Akceptacja"));
            model.Select("B");
            var host = new GameObject("B719");
            host.SetActive(false);
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            var target = new RenderTexture(1920, 1080, 24);
            try
            {
                panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                panel.clearColor = true; // Clear uncovered pixels when switching skins.
                panel.targetTexture = target;
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = panel;
                host.SetActive(true);
                foreach (var id in new[] { "dysp", "list" })
                {
                    var skin = SkinCatalog.Items.Single(s => s.Info.id == id);
                    var view = skin.Create("Offers");
                    document.rootVisualElement.Clear();
                    document.rootVisualElement.Add(view);
                    view.Q<Label>("kind").text = "Karta trasy";
                    view.Q<Label>("number").text = model.Selected;
                    yield return null;
                    yield return null;
                    Capture(id + "-before", target);
                    Wave27RouteRoles.Bind(view, skin, "A", model.Selected);
                    yield return null;
                    yield return null;
                    Capture(id + "-after", target);
                    var active = view.Q<Label>("active-route");
                    var preview = view.Q<Label>("offer-preview");
                    Assert.AreEqual("Aktywny kurs · A", active.text);
                    Assert.AreEqual("Podgląd oferty · B", preview.text);
                    Assert.Greater(active.worldBound.height, 0);
                    Assert.Greater(preview.worldBound.height, 0);
                    Assert.LessOrEqual(active.worldBound.yMax, preview.worldBound.yMin);
                }
            }
            finally
            {
                host.SetActive(false);
                Object.Destroy(host);
                Object.Destroy(panel);
                Object.Destroy(target);
            }
        }

        static void Capture(string name, RenderTexture target)
        {
            string dir = System.Environment.GetEnvironmentVariable("B719_CAPTURE");
            if (string.IsNullOrEmpty(dir)) return;
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(image);
            }
        }
    }
}
