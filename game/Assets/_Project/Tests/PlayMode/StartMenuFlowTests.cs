using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Controls;
using Game.Gameplay;
using Game.Rendering;
using Game.UI;
using Game.UI.Skins.MainMenu;
using PauseCommand = Game.UI.Skins.MainMenu.MenuCommand;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    // Separate fixture so the flow tests' setup never clears unrelated control settings.
    public class StartMenuProfileTests
    {
        [Test]
        public void Reopen_ReadsAppliedProfile_WithoutPersistingLaunchOverrides()
        {
            const string light = StartMenuOptions.PrefLighting;
            const string tier = QualityTiers.SavedTierKey;
            const string fps = "diag.targetFps";
            int? oldLight = PlayerPrefs.HasKey(light) ? PlayerPrefs.GetInt(light) : (int?)null;
            int? oldCap = PlayerPrefs.HasKey(fps) ? PlayerPrefs.GetInt(fps) : (int?)null;
            string oldTier = PlayerPrefs.HasKey(tier) ? QualityTiers.SavedTier : null;
            string activeTier = QualityTiers.Current;
            int target = Application.targetFrameRate, sync = QualitySettings.vSyncCount;
            try
            {
                PlayerPrefs.DeleteKey(light);
                PlayerPrefs.DeleteKey(tier);
                PlayerPrefs.DeleteKey(fps);
                CheckMenu("High", 60, false); // A, synthetic hardware choice

                PlayerPrefs.SetInt(light, 0);
                Assert.AreEqual("overcast", StartMenuOptions.Load().LightingId);
                PlayerPrefs.SetInt(light, 1);
                PlayerPrefs.SetString(tier, "Low");
                PlayerPrefs.SetInt(fps, 30);
                CheckMenu("Low", 30, true);  // B
                CheckMenu("High", 60, true); // C, effective values after launch flags
                CheckMenu("Low", 30, true);  // next launch without flags
                CheckMenu("Low", -1, true);  // uncapped or paced by VSync
            }
            finally
            {
                if (oldLight.HasValue) PlayerPrefs.SetInt(light, oldLight.Value); else PlayerPrefs.DeleteKey(light);
                if (oldCap.HasValue) PlayerPrefs.SetInt(fps, oldCap.Value); else PlayerPrefs.DeleteKey(fps);
                if (oldTier != null) PlayerPrefs.SetString(tier, oldTier); else PlayerPrefs.DeleteKey(tier);
                QualityTiers.Apply(activeTier);
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = target;
            }
        }

        static void CheckMenu(string tier, int target, bool migrated)
        {
            Assert.IsTrue(QualityTiers.Apply(tier));
            Application.targetFrameRate = target;
            string lighting = migrated ? "lowsun" : "clear";
            for (int open = 0; open < 2; open++)
            {
                var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null);
                try
                {
                    Assert.AreEqual($"[CONTROLS] menu-start scene=A light={lighting} tier={tier} fps={target}",
                        menu.Options.StartLine("A"));
                    Assert.AreEqual(migrated ? 1 : -1, PlayerPrefs.GetInt(StartMenuOptions.PrefLighting, -1));
                    Assert.AreEqual(migrated, PlayerPrefs.HasKey(QualityTiers.SavedTierKey));
                    if (migrated) Assert.AreEqual("Low", QualityTiers.SavedTier);
                    Assert.AreEqual(migrated ? 30 : -1, PlayerPrefs.GetInt("diag.targetFps", -1));
                    if (target == -1)
                    {
                        var buttons = menu.GetComponentsInChildren<Button>(true);
                        Assert.AreEqual(buttons.Single(b => b.name == "60 FPS").image.color,
                            buttons.Single(b => b.name == "30 FPS").image.color, "Neither cap should be highlighted");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(menu.gameObject); }
            }
        }
    }

    /// <summary>Owner feel-test flow: start menu options, [CONTROLS] logging, settings (camera), return to the menu.</summary>
    public class StartMenuFlowTests
    {
        string m_Tier; int m_Fps;
        string m_PreviousRegionPref;

        [SetUp]
        public void SetUp()
        {
            m_PreviousRegionPref = PlayerPrefs.HasKey(BootMenu.PrefRegion) ? PlayerPrefs.GetString(BootMenu.PrefRegion) : null;
            PlayerPrefs.DeleteKey(ControlSettings.PrefKey);
            PlayerPrefs.DeleteKey(StartMenuOptions.PrefLighting);
            m_Tier = QualityTiers.Current; m_Fps = Application.targetFrameRate;
            StartRequest.Consume(out _, out _); StartRequest.ConsumeLighting();
        }

        [TearDown]
        public void TearDown()
        {
            if (m_PreviousRegionPref == null) PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
            else PlayerPrefs.SetString(BootMenu.PrefRegion, m_PreviousRegionPref);
            PlayerPrefs.Save();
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
        public IEnumerator BootRestoresWheelButtonWhenPauseLastUsedControls()
        {
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);
            yield return null;
            var boot = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            var prior = Game.UI.Settings.PcSettingsPanel.Create(null);
            int oldTab = prior.Tab;
            prior.ShowTab(Game.UI.Settings.PcSettingsTexts.TabControls);
            prior.Cancel();
            yield return null;
            // Closing the pause settings clears its scene-specific callback.
            Game.UI.Settings.PcSettingsPanel.OpenControlSettings = null;
            boot.MainMenu.Model.Settings();
            var panel = UnityEngine.Object.FindAnyObjectByType<Game.UI.Settings.PcSettingsPanel>();
            try
            {
                Assert.AreEqual(Game.UI.Settings.PcSettingsTexts.TabControls, panel.Tab);
                Assert.IsNotNull(Find(panel.gameObject, Game.UI.Settings.PcSettingsTexts.ControlsWheel));
            }
            finally
            {
                panel.ShowTab(oldTab);
                panel.Cancel();
            }
            yield return null;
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
            Assert.IsNotNull(boot.MainMenu, "start menu missing");
            Click(boot.OpenCreatorMenu().gameObject, "Plac testowy");   // menu-start log + scene load
            Assert.IsTrue(GameLoader.Loading, "loading screen from the first frame");
            var loading = UnityEngine.Object.FindAnyObjectByType<LoadingScreen>();
            Assert.IsNotNull(loading);
            Assert.AreSame(Resources.Load<Texture2D>(BootMenu.BackgroundResource),
                loading.GetComponentInChildren<RawImage>().texture);
            float shown = 0f, limit = Time.realtimeSinceStartup + 60f;
            while (GameLoader.Loading && Time.realtimeSinceStartup < limit)
            {
                var screen = UnityEngine.Object.FindAnyObjectByType<LoadingScreen>();
                if (screen != null) { Assert.GreaterOrEqual(screen.Shown, shown, "the bar never goes back"); shown = screen.Shown; }
                yield return null;
            }
            Assert.IsFalse(GameLoader.Loading, "start finished");
            yield return null;
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<LoadingScreen>(), "screen removed");
            Assert.IsFalse(AudioListener.pause);
            var lab = UnityEngine.Object.FindAnyObjectByType<DrivingLabBootstrap>();
            Assert.IsNotNull(lab, "DrivingLab did not start");
            Assert.IsTrue(lab.StepStart(), "the start was completed");
            var hud = UnityEngine.Object.FindAnyObjectByType<Game.UI.Driving.DrivingHud>();
            Click(hud.gameObject, "Menu");
            yield return null;
            var pause = UnityEngine.Object.FindAnyObjectByType<MainMenuScreen>();
            Assert.IsNotNull(pause.Model.Pause);
            Assert.Zero(Time.timeScale);
            Assert.IsTrue(AudioListener.pause);
            var input = lab.GetComponent<PcInputBridge>();
            input.Actions.SetOverride(DrivingActionCatalog.KeyboardMap, DrivingActionCatalog.ParkingBrake, 0, "<Keyboard>/leftShift");
            input.Actions.SetOverride(DrivingActionCatalog.GamepadMap, DrivingActionCatalog.ParkingBrake, 0, "<Gamepad>/buttonNorth");
            var parking = pause.Model.Pause.Bindings().Single(row => row.action == "Hamulec postojowy");
            Assert.AreEqual("Lewy Shift", parking.keyboard);
            Assert.AreEqual("Y", parking.pad);
            pause.Model.Run(PauseCommand.Settings);
            yield return null;
            UnityEngine.Object.FindAnyObjectByType<Game.UI.Settings.PcSettingsPanel>().Cancel();
            yield return null; yield return null;
            Assert.Zero(Time.timeScale);
            pause.Back();
            yield return null;
            Assert.Greater(Time.timeScale, 0f);
            Assert.IsFalse(AudioListener.pause);
            Click(hud.gameObject, "Menu");
            yield return null;
            UnityEngine.Object.FindAnyObjectByType<MainMenuScreen>().Model.Run(PauseCommand.Exit);
            yield return null; yield return null;
            Assert.Greater(Time.timeScale, 0f);
            Assert.IsFalse(AudioListener.pause);
            boot = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(boot, "Boot scene not reloaded");
            Assert.IsNotNull(boot.MainMenu, "start menu missing after returning");
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<DrivingLabBootstrap>());
        }

        /// <summary>A place that cannot be loaded ends in the menu with a sentence for the player, not on a black screen.</summary>
        [UnityTest]
        public IEnumerator FailedLoad_ReturnsToMenuWithNotice()
        {
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);
            yield return null;
            LogAssert.Expect(LogType.Error, new Regex(@"^\[STARTUP\] failed stage=read"));
            var model = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>().MainMenu.Model;
            model.Drive("no_such_place");
            Assert.IsTrue(GameLoader.Loading, "the main menu uses the same loader as the creator menu");
            float limit = Time.realtimeSinceStartup + 30f;
            while (GameLoader.Loading && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsFalse(GameLoader.Loading);
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<LoadingScreen>());
            Assert.IsFalse(Game.Core.StartupGate.Active);
            Assert.IsFalse(AudioListener.pause);
            var menu = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>()?.MainMenu;
            Assert.IsNotNull(menu, "menu is back");
            var root = menu.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            var notice = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "notice");
            Assert.AreEqual(LoadingTexts.NotInBuild, notice.text);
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
            Click(menu.gameObject, BootMenu.RegionPrevName);
            Assert.AreEqual("ok-b", menu.CurrentRegion.Id);
            UnityEngine.Object.Destroy(menu.gameObject);
            yield return null;

            var reopened = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null, null, regions);
            try { Assert.AreEqual("ok-c", reopened.CurrentRegion.Id, "new Boot opens the last launched region"); }
            finally { UnityEngine.Object.Destroy(reopened.gameObject); }
        }

        [UnityTest]
        public IEnumerator Menu_RegionPicker_RemembersBothCorridors_AcrossWrapAndSingleEntryGroup()
        {
            PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
            const string dw669 = "Etap 1 · DW669", dk65 = "Etap 3 · DK65";
            var regions = new List<BootRegionChoice>
            {
                new BootRegionChoice("a", "Bacieczki", "Ul. Narodowych Sił Zbrojnych", true, null, dw669),
                new BootRegionChoice("b", "Starosielce", "Al. Niepodległości", true, null, dw669),
                new BootRegionChoice("c", "Za Downarami", "Przed zjazdem na DW670", true,
                    () => Assert.Fail("Odcinek przejazdowy uruchomił start"), dk65, noStart: true),
                new BootRegionChoice("d", "Grajewo", "Ul. Ełcka", false,
                    () => Assert.Fail("Niedostępny odcinek uruchomił start"), dk65),
                new BootRegionChoice("e", "Łapy", "", true, null, "DW678"),
            };
            var menu = BootMenu.Create(null, StartMenuOptions.Load(), new List<(string, Action)> { ("A", () => { }) }, null, null, regions);
            try
            {
                yield return null;
                Click(menu.gameObject, BootMenu.RegionPrevName);
                Assert.AreEqual("b", menu.CurrentRegion.Id);
                Click(menu.gameObject, BootMenu.RegionNextName);
                Assert.AreEqual("a", menu.CurrentRegion.Id);
                Click(menu.gameObject, BootMenu.RegionPrevName);
                Assert.AreEqual("b", menu.CurrentRegion.Id);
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
                Assert.IsFalse(start.interactable);
                Assert.AreEqual(BootMenu.RegionMissingLabel, start.GetComponentInChildren<Text>().text);
                start.onClick.Invoke();
                Click(menu.gameObject, "RegionGroupNext");
                Assert.AreEqual("e", menu.CurrentRegion.Id);
                Click(menu.gameObject, BootMenu.RegionNextName);
                Click(menu.gameObject, BootMenu.RegionPrevName);
                Assert.AreEqual("e", menu.CurrentRegion.Id, "both directions wrap in the singleton");

                Click(menu.gameObject, "RegionGroupNext");
                Assert.AreEqual("b", menu.CurrentRegion.Id, "group wrap restores DW669 without any region steps");
                Click(menu.gameObject, "RegionGroupNext");
                Assert.AreEqual("d", menu.CurrentRegion.Id, "return to DK65 needs no region steps");
                Assert.IsFalse(start.interactable);
                Assert.AreEqual(BootMenu.RegionMissingLabel, start.GetComponentInChildren<Text>().text);
                Click(menu.gameObject, BootMenu.RegionPrevName);
                Click(menu.gameObject, "RegionGroupPrev");
                Click(menu.gameObject, "RegionGroupNext");
                Assert.AreEqual("c", menu.CurrentRegion.Id, "the remembered entry can also be a transit tile");
                Assert.IsFalse(start.interactable);
                Assert.AreEqual("Odcinek tylko do przejazdu", start.GetComponentInChildren<Text>().text);
                start.onClick.Invoke();
                Assert.IsFalse(PlayerPrefs.HasKey(BootMenu.PrefRegion), "browsing never saves a launch");
            }
            finally
            {
                UnityEngine.Object.Destroy(menu.gameObject);
            }
        }

        // The EditMode assembly references these fixtures through Game.Tests.PlayMode.
        public static string RegionAfterCatalogChange(bool removeViewed, bool siblingAvailable)
        {
            var oldEventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            string previous = PlayerPrefs.HasKey(BootMenu.PrefRegion) ? PlayerPrefs.GetString(BootMenu.PrefRegion) : null;
            var first = new BootRegionChoice("a1", "A1", "", true, null, "A", noStart: true);
            var sibling = new BootRegionChoice("a2", "A2", "", siblingAvailable, null, "A");
            var viewed = new BootRegionChoice("a3", "A3", "", true, null, "A");
            var regions = new[] { first, sibling, viewed, new BootRegionChoice("b1", "B1", "", true, null, "B") };
            BootMenu menu = null;
            try
            {
                PlayerPrefs.SetString(BootMenu.PrefRegion, viewed.Id);
                menu = BootMenu.Create(null, StartMenuOptions.Load(), new[] { ("A", (Action)(() => { })) }, null, regions: regions);
                Click(menu.gameObject, "RegionGroupNext");
                regions[1] = removeViewed ? sibling : viewed;
                regions[2] = removeViewed ? new BootRegionChoice("a4", "A4", "", false, null, "A") : sibling;
                Click(menu.gameObject, "RegionGroupPrev");
                return menu.CurrentRegion.Id;
            }
            finally
            {
                if (menu != null) UnityEngine.Object.DestroyImmediate(menu.gameObject);
                var testEventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                if (oldEventSystem == null && testEventSystem != null)
                    UnityEngine.Object.DestroyImmediate(testEventSystem.gameObject);
                if (previous == null) PlayerPrefs.DeleteKey(BootMenu.PrefRegion);
                else PlayerPrefs.SetString(BootMenu.PrefRegion, previous);
            }
        }

        public static GameObject CreateRegionCaptureMenu(Camera camera, RegionCatalog catalog, HashSet<string> installed,
            out Func<string> selected, out Func<bool> canStart)
        {
            var regions = catalog.regions.OrderBy(r => r.stage).GroupBy(r => r.MenuGroup).SelectMany(g => g)
                .Select(r => new BootRegionChoice(r.id, r.label, r.description, installed.Contains(r.id),
                    () => { }, r.MenuGroup, noStart: installed.Contains(r.id) && r.noStart)).ToArray();
            var menu = BootMenu.Create(camera, StartMenuOptions.Load(),
                new[] { ("Plac testowy", (Action)(() => { })) }, null, regions: regions, openPcSettings: () => { });
            menu.OverrideScreen(new Vector2(960, 540), new Rect(0, 0, 960, 540), 96, true);
            EventSystem.current.SetSelectedGameObject(menu.FirstItem);
            var startButton = menu.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == BootMenu.RegionStartName);
            selected = () => menu.CurrentRegion.Id;
            canStart = () => startButton.interactable;
            return menu.gameObject;
        }
    }
}
