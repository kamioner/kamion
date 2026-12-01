using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Controls;
using Game.Gameplay;
using Game.Rendering;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>Owner feel-test flow: start menu options, [CONTROLS] logging, settings (camera), return to the menu.</summary>
    public class StartMenuFlowTests
    {
        string m_Tier; int m_Fps;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(ControlSettings.PrefKey);
            PlayerPrefs.DeleteKey(StartMenuOptions.PrefLighting);
            m_Tier = QualityTiers.Current; m_Fps = Application.targetFrameRate;
            StartRequest.Consume(out _, out _); StartRequest.ConsumeLighting();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(ControlSettings.PrefKey);
            PlayerPrefs.DeleteKey(StartMenuOptions.PrefLighting);
            QualityTiers.Apply(m_Tier); Application.targetFrameRate = m_Fps;
        }

        static void Click(GameObject root, string buttonName)
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true))
                if (b.name == buttonName) { b.onClick.Invoke(); return; }
            Assert.Fail("button not found: " + buttonName);
        }

        [UnityTest]
        public IEnumerator Menu_OptionsApplyPersistAndLog_StartLogsWholeChoice()
        {
            string started = null;
            var starts = new List<(string, Action)> { ("Trasa test", () => started = "route"), ("DrivingLab test", () => started = "lab") };
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), starts, null);
            yield return null;

            LogAssert.Expect(LogType.Log, new Regex(@"\[CONTROLS\] menu light=dusk"));
            Click(menu.gameObject, "Zmierzch");
            Assert.AreEqual("dusk", menu.Options.LightingId);
            Assert.AreEqual(2, PlayerPrefs.GetInt(StartMenuOptions.PrefLighting), "time of day persists");

            LogAssert.Expect(LogType.Log, new Regex(@"\[CONTROLS\] menu tier=Medium"));
            Click(menu.gameObject, "średnia");
            Assert.AreEqual("Medium", QualityTiers.Current);
            Assert.AreEqual("Medium", QualityTiers.SavedTier, "tier persists");

            LogAssert.Expect(LogType.Log, new Regex(@"\[CONTROLS\] menu fps=60"));
            Click(menu.gameObject, "60 FPS");
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(60, QualityTiers.SavedFrameRate);

            LogAssert.Expect(LogType.Log, new Regex(@"\[CONTROLS\] menu-start scene=Trasa test light=dusk tier=Medium fps=60"));
            Click(menu.gameObject, "Trasa test");
            Assert.AreEqual("route", started);
            UnityEngine.Object.Destroy(menu.gameObject);
        }

        [UnityTest]
        public IEnumerator Menu_ShowsAllOptionRows_AndSettingsEntry()
        {
            bool settings = false;
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, () => settings = true);
            yield return null;
            foreach (string n in new[] { "Pochmurno", "Niskie słońce", "Zmierzch", "niska", "średnia", "wysoka", "ultra", "30 FPS", "60 FPS" })
                Assert.IsNotNull(Find(menu.gameObject, n), "missing control: " + n);
            Click(menu.gameObject, "Ustawienia sterowania");
            Assert.IsTrue(settings);
            UnityEngine.Object.Destroy(menu.gameObject);
        }

        /// <summary>D87: the menu always has a background under the block (photo + scrim, or the dark fallback), drawn first,
        /// outside the safe area (not a menu item); the panel covers every menu item. §7 p.2: the footer follows the form factor.</summary>
        [UnityTest]
        public IEnumerator Menu_Backdrop_UnderBlock_AndFooterFollowsFormFactor()
        {
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null);
            menu.OverrideScreen(new Vector2(1920f, 1080f), new Rect(0f, 0f, 1920f, 1080f), 96f, true);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var backdrop = menu.transform.Find(BootMenu.BackdropName);
            Assert.IsNotNull(backdrop, "backdrop present");
            Assert.AreEqual(0, backdrop.GetSiblingIndex(), "backdrop drawn first, under the safe area");
            Assert.IsFalse(backdrop.IsChildOf(menu.SafeAreaRect), "backdrop is not a menu item");
            Assert.AreEqual(menu.HasBackgroundPhoto, backdrop.Find(BootMenu.BackdropPhotoName) != null, "photo only when the texture ships");
            RectTransform panel = null;
            foreach (var rt in backdrop.GetComponentsInChildren<RectTransform>(false)) if (rt.name == BootMenu.BackdropPanelName) panel = rt;
            Assert.IsNotNull(panel, "block panel active");
            var pc = new Vector3[4]; panel.GetWorldCorners(pc);
            var pr = Rect.MinMaxRect(pc[0].x, pc[0].y, pc[2].x, pc[2].y);
            foreach (var t in menu.SafeAreaRect.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                var c = new Vector3[4]; t.rectTransform.GetWorldCorners(c);
                Assert.IsTrue(pr.Contains(c[0]) && pr.Contains(c[2]), "panel covers " + t.transform.parent.name + "/" + t.name);
            }
            StringAssert.Contains("Esc", menu.FooterText);
            StringAssert.DoesNotContain("przycisk Menu", menu.FooterText);
            menu.OverrideScreen(new Vector2(2400f, 1080f), new Rect(0f, 0f, 2400f, 1080f), 400f, false);
            StringAssert.Contains("przycisk Menu", menu.FooterText);
            UnityEngine.Object.Destroy(menu.gameObject);
        }

        [UnityTest]
        public IEnumerator Menu_InformacjeOpensAbout_CloseReturns()
        {
            bool about = false;
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null, () => about = true);
            yield return null;
            Click(menu.gameObject, BootMenu.AboutLabel);
            Assert.IsTrue(about, "Informacje button calls back");
            UnityEngine.Object.Destroy(menu.gameObject);

            bool closed = false;
            LogAssert.Expect(LogType.Log, new Regex(@"\[ABOUT\] opened blocks=\d+ problems=0"));
            var p = AboutPanel.Create(null, () => closed = true);
            yield return null;
            Assert.Greater(p.Document.Blocks.Count, 20, "attribution blocks parsed");
            Click(p.gameObject, AboutPanel.CloseLabel);
            yield return null;
            Assert.IsTrue(closed);
            Assert.IsTrue(p == null, "panel destroyed on close");
        }

        static Button Find(GameObject root, string name)
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true)) if (b.name == name) return b;
            return null;
        }

        [UnityTest]
        public IEnumerator SettingsPanel_CameraRows_EditSaveAndLog()
        {
            var s = ControlSettings.Load();
            var p = ControlSettingsPanel.Create(null, s, null, null);
            yield return null;
            LogAssert.Expect(LogType.Log, new Regex(@"\[CONTROLS\] changed .*headMotion=off"));
            Click(p.gameObject, "wyłączony");
            Assert.IsFalse(s.headMotion);
            Assert.IsFalse(ControlSettings.Load().headMotion, "saved");
            UnityEngine.Object.Destroy(p.gameObject);
        }

        [Test]
        public void StartRequest_CarriesLightingOnce()
        {
            StartRequest.Set("G3-A", 12f, 450f, "lowsun");
            Assert.AreEqual("lowsun", StartRequest.ConsumeLighting());
            Assert.AreEqual("", StartRequest.ConsumeLighting());
            StartRequest.Consume(out _, out _);
        }

        [UnityTest]
        public IEnumerator BootScene_ShowsMenu_AndDrivingLabReturnsToItWithoutRestart()
        {
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);
            yield return null;
            var boot = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(boot);
            Assert.IsNotNull(boot.Menu, "start menu missing");
            Click(boot.Menu.gameObject, "Plac testowy");   // menu-start log + scene load
            yield return null; yield return null;
            var lab = UnityEngine.Object.FindAnyObjectByType<DrivingLabBootstrap>();
            Assert.IsNotNull(lab, "DrivingLab did not start");
            lab.ReturnToMenu();
            yield return null; yield return null;
            boot = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(boot, "Boot scene not reloaded");
            Assert.IsNotNull(boot.Menu, "start menu missing after returning");
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<DrivingLabBootstrap>());
        }

        /// <summary>ADR 0229: the region picker starts on the first region in the APK, greys out a missing one (start
        /// button disabled, no action), starts an available one and remembers it.</summary>
        [UnityTest]
        public IEnumerator Menu_RegionPicker_GreysMissing_StartsAvailable_RemembersPick()
        {
            PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
            string started = null;
            var regions = new List<BootRegionChoice>
            {
                new BootRegionChoice("missing-a", "Brak A", "brak w tym APK", false, () => started = "missing-a"),
                new BootRegionChoice("ok-b", "Region B", "trasa 1,0 km", true, () => started = "ok-b"),
                new BootRegionChoice("ok-c", "Region C", "trasa 2,0 km", true, () => started = "ok-c"),
            };
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null, null, regions);
            yield return null;
            Assert.AreEqual(1, menu.RegionIndex, "first region present in the APK");
            Click(menu.gameObject, BootMenu.RegionPrevName);
            Assert.AreEqual(0, menu.RegionIndex);
            Button start = null;
            foreach (var b in menu.GetComponentsInChildren<Button>(true)) if (b.name == BootMenu.RegionStartName) start = b;
            Assert.IsNotNull(start);
            Assert.IsFalse(start.interactable, "missing region: start disabled");
            start.onClick.Invoke();
            Assert.IsNull(started, "missing region never starts");
            Click(menu.gameObject, BootMenu.RegionPrevName);   // wraps to the last one
            Assert.AreEqual(2, menu.RegionIndex);
            Assert.IsTrue(start.interactable);
            LogAssert.Expect(LogType.Log, new Regex(@"\[CONTROLS\] menu-start scene=region ok-c"));
            Click(menu.gameObject, BootMenu.RegionStartName);
            Assert.AreEqual("ok-c", started);
            Assert.AreEqual("ok-c", PlayerPrefs.GetString(BootMenu.PrefRegion));
            Assert.AreEqual(2, BootMenu.InitialRegionIndex(regions, "ok-c"), "stored pick comes back");
            Assert.AreEqual(1, BootMenu.InitialRegionIndex(regions, "missing-a"), "stored pick missing from the APK: first available");
            Assert.AreEqual(-1, BootMenu.InitialRegionIndex(new List<BootRegionChoice> { regions[0] }, ""), "nothing in the APK: no picker");
            PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
            UnityEngine.Object.Destroy(menu.gameObject);
        }

        [UnityTest]
        public IEnumerator Menu_RegionPicker_StepsWithinCorridor_ThenSwitchesCorridor()
        {
            PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
            const string dw669 = "Etap 1 · DW669", dk65 = "Etap 3 · DK65";
            var regions = new List<BootRegionChoice>
            {
                new BootRegionChoice("a", "Bacieczki", "Ul. Narodowych Sił Zbrojnych", true, null, dw669),
                new BootRegionChoice("b", "Starosielce", "Al. Niepodległości", true, null, dw669),
                new BootRegionChoice("c", "Za Downarami", "Przed zjazdem na DW670", true,
                    () => Assert.Fail("Odcinek przejazdowy uruchomił start"), dk65, noStart: true),
                new BootRegionChoice("d", "Grajewo", "Ul. Ełcka", false, null, dk65),
            };
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null, null, regions);
            try
            {
                yield return null;
                Click(menu.gameObject, BootMenu.RegionPrevName);
                Assert.AreEqual("b", menu.CurrentRegion.Id);
                Click(menu.gameObject, BootMenu.RegionNextName);
                Assert.AreEqual("a", menu.CurrentRegion.Id);
                Click(menu.gameObject, "RegionGroupNext");
                Assert.AreEqual("c", menu.CurrentRegion.Id);
                Assert.AreEqual(dk65, menu.CurrentRegion.Group);
                Button start = null;
                foreach (var b in menu.GetComponentsInChildren<Button>(true))
                    if (b.name == BootMenu.RegionStartName) start = b;
                Assert.IsNotNull(start);
                Assert.IsFalse(start.interactable);
                Assert.AreEqual("Odcinek tylko do przejazdu", start.GetComponentInChildren<Text>().text);
                start.onClick.Invoke();
                Click(menu.gameObject, BootMenu.RegionNextName);
                Assert.AreEqual("d", menu.CurrentRegion.Id);
                Assert.AreEqual(BootMenu.RegionMissingLabel, start.GetComponentInChildren<Text>().text);
                Click(menu.gameObject, "RegionGroupNext");
                Assert.AreEqual("a", menu.CurrentRegion.Id);
            }
            finally
            {
                UnityEngine.Object.Destroy(menu.gameObject);
            }
        }
    }
}
