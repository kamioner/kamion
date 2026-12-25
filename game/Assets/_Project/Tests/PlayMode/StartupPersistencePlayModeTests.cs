using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Game.Controls;
using Game.Core.Settings;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class StartupPersistencePlayModeTests
    {
        public enum Profile { Missing, Empty, Damaged, Old, Future }

        const string Region = "bialystok-industrial-c";
        const string Keyboard = DrivingActionCatalog.KeyboardMap;
        const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        static readonly string[] HudInts = { HudPreferences.PrefDetail, HudPreferences.PrefCab, HudPreferences.PrefMirrorWide };
        static readonly string[] HudFloats =
        {
            HudPreferences.PrefMirrorSize, HudPreferences.PrefMirrorDrop, HudPreferences.PrefMirrorInset,
            HudPreferences.PrefMirrorYaw, HudPreferences.PrefMirrorPitch, UiPreferences.PrefHudScale
        };

        [UnityTest]
        public IEnumerator BootAndDrivingSettings_UseSafeValues([Values] Profile profile)
        {
            string directory = Path.Combine(Path.GetTempPath(), "kamion-boot-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var storeField = typeof(PcSettingsRuntime).GetField("s_Store", PrivateStatic);
            var currentField = typeof(PcSettingsRuntime).GetField("s_Current", PrivateStatic);
            var appliedField = typeof(PcSettingsRuntime).GetField("s_DisplayApplied", PrivateStatic);
            var originField = typeof(PcSettingsRuntime).GetField("s_LoadedFrom", PrivateStatic);
            var oldStore = storeField.GetValue(null);
            var oldCurrent = currentField.GetValue(null);
            var oldApplied = appliedField.GetValue(null);
            var oldOrigin = originField.GetValue(null);
            int oldQuality = QualitySettings.GetQualityLevel();
            int oldVsync = QualitySettings.vSyncCount;
            int oldFps = Application.targetFrameRate;
            int oldSleep = Screen.sleepTimeout;
            bool custom = profile == Profile.Old || profile == Profile.Future;
            var store = new PcSettingsStore(directory);
            storeField.SetValue(null, store);
            currentField.SetValue(null, null);
            var oldAudio = new PcVolumeSettings
            {
                master = AudioListener.volume, engine = Game.Core.AudioMixLevels.Engine,
                ambient = Game.Core.AudioMixLevels.Ambient, ui = Game.Core.AudioMixLevels.Ui,
                gpsVoice = Game.Core.AudioMixLevels.GpsVoice
            };
            var hudInts = Array.ConvertAll(HudInts, key => PlayerPrefs.GetInt(key, int.MinValue));
            var hudFloats = Array.ConvertAll(HudFloats, key => PlayerPrefs.GetFloat(key, float.MinValue));
            string futureKey = "test.startup.futureHud." + Guid.NewGuid().ToString("N");
            try
            {
                foreach (string key in HudInts) PlayerPrefs.DeleteKey(key);
                foreach (string key in HudFloats) PlayerPrefs.DeleteKey(key);
                if (custom) PlayerPrefs.SetInt(HudPreferences.PrefDetail, (int)HudDetail.Extended);
                if (profile == Profile.Future)
                {
                    PlayerPrefs.SetInt(HudPreferences.PrefMirrorWide, 0);
                    PlayerPrefs.SetString(futureKey, "future value");
                }
                if (profile == Profile.Empty) PlayerPrefs.SetString(HudPreferences.PrefMirrorWide, "");
                if (profile == Profile.Damaged)
                {
                    PlayerPrefs.SetInt(HudPreferences.PrefMirrorWide, -1);
                    PlayerPrefs.SetFloat(HudPreferences.PrefMirrorSize, -1f);
                }
                HudPreferences.Reload();
                UiPreferences.Reload();
                WriteProfile(store.FilePath, profile, "{\"volumes\":{\"master\":0.5}}",
                    "{\"schemaVersion\":9,\"volumes\":{\"master\":0.5},\"newField\":[{}]}");

                SceneManager.LoadScene("Boot", LoadSceneMode.Single);
                yield return null;
                Assert.IsNotNull(Object.FindAnyObjectByType<GameBootstrap>()?.MainMenu);
                Assert.AreEqual(custom ? 0.5f : 1f, AudioListener.volume);
                Assert.IsTrue(PcSettingsRuntime.Current.volumes.gpsVoice);
                Assert.AreEqual(PcSettingsData.DefaultFpsCap, PcSettingsRuntime.Current.fpsCap);
                Assert.AreEqual(profile == Profile.Empty || profile == Profile.Damaged, File.Exists(store.CorruptPath));
                var hud = HudPreferences.Current;
                Assert.AreEqual(custom ? HudDetail.Extended : HudDetail.Minimal, hud.Detail);
                Assert.AreEqual(profile != Profile.Future, hud.MirrorWide);
                Assert.AreEqual(HudPreferences.MirrorSizeDefault, hud.MirrorSize);
                if (profile == Profile.Future) Assert.AreEqual("future value", PlayerPrefs.GetString(futureKey));

                var feel = PadKeyboardFeel.Defaults();
                using var actions = new DrivingActions();
                string wipersDefault = actions.EffectivePath(Keyboard, DrivingActionCatalog.CycleWipers, 0);
                actions.SetOverride(Keyboard, DrivingActionCatalog.Throttle, 0, "<Keyboard>/numpad1");
                string legacy = actions.SaveOverrides();
                var future = InputBindingsStore.Defaults(feel);
                future.OverridesJson = legacy;
                future.Tuning.StickExponent = 2f;
                string futureJson = future.ToJson().Replace("\"schema\":1", "\"schema\":9,\"newField\":{\"items\":[true]}");
                string path = Path.Combine(directory, InputBindingsStore.FileName);
                WriteProfile(path, profile, legacy, futureJson);
                var bindings = InputBindingsStore.LoadFromFile(path, feel);
                Assert.IsTrue(actions.LoadOverrides(bindings.OverridesJson));
                actions.Enable();
                yield return null;
                Assert.AreEqual(custom ? "<Keyboard>/numpad1" : "<Keyboard>/w", actions.EffectivePath(Keyboard, DrivingActionCatalog.Throttle, 0));
                Assert.AreEqual(wipersDefault, actions.EffectivePath(Keyboard, DrivingActionCatalog.CycleWipers, 0));
                Assert.AreEqual(profile == Profile.Future ? 2f : feel.stickExponent, bindings.Tuning.StickExponent);
                Assert.AreEqual(profile == Profile.Empty || profile == Profile.Damaged, File.Exists(path + ".bad"));
            }
            finally
            {
                for (int i = 0; i < HudInts.Length; i++)
                    if (hudInts[i] == int.MinValue) PlayerPrefs.DeleteKey(HudInts[i]); else PlayerPrefs.SetInt(HudInts[i], hudInts[i]);
                for (int i = 0; i < HudFloats.Length; i++)
                    if (hudFloats[i] == float.MinValue) PlayerPrefs.DeleteKey(HudFloats[i]); else PlayerPrefs.SetFloat(HudFloats[i], hudFloats[i]);
                PlayerPrefs.DeleteKey(futureKey);
                PlayerPrefs.Save();
                HudPreferences.Reload();
                UiPreferences.Reload();
                PcSettingsRuntime.ApplyAudio(oldAudio);
                QualitySettings.SetQualityLevel(oldQuality);
                QualitySettings.vSyncCount = oldVsync;
                Application.targetFrameRate = oldFps;
                Screen.sleepTimeout = oldSleep;
                storeField.SetValue(null, oldStore);
                currentField.SetValue(null, oldCurrent);
                appliedField.SetValue(null, oldApplied);
                originField.SetValue(null, oldOrigin);
                Directory.Delete(directory, true);
            }
        }

        static void WriteProfile(string path, Profile profile, string legacy, string future)
        {
            string text = profile switch
            {
                Profile.Empty => "",
                Profile.Damaged => "{\"broken\":",
                Profile.Old => legacy,
                Profile.Future => future,
                _ => null
            };
            if (text != null) File.WriteAllText(path, text);
        }

        [TestCase(null, "tykocin")]
        [TestCase("", "tykocin")]
        [TestCase("{broken", "tykocin")]
        [TestCase("removed-in-new-version", "tykocin")]
        [TestCase("s8", "s8")]
        [TestCase("-", null)]
        public void Navigation_OnlyKnownTripPreferencesChangeTheDefault(string saved, string expected)
        {
            var catalog = new NavTripsData { trips = new[] { new NavTripData { id = "s8" } } };
            Assert.AreEqual(expected, NavStreamFollower.ChooseTrip(Array.Empty<string>(), saved, "tykocin", catalog));
        }

        [UnityTest]
        public IEnumerator Navigation_RestoresOnlyValidDestination([Values(null, "", "{broken", "NaN;-298", "-172;Infinity", "-172;-298")] string saved)
        {
            const string key = "nav.dest." + Region;
            string old = PlayerPrefs.GetString(key, null);
            var host = new GameObject("Startup GPS test");
            try
            {
                if (saved == null) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, saved);
                var nav = NavigationService.Install(host, host.transform, null, null, Region);
                Assert.IsTrue(nav.Ready);
                bool valid = saved == "-172;-298";
                var restore = typeof(NavigationService).GetField("m_RestoreAt", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.AreEqual(valid, (float)restore.GetValue(nav) >= 0f, "only finite coordinates may reach route planning");
                yield return new WaitForSecondsRealtime(0.7f);
                Assert.AreEqual(valid, nav.HasPin);
                if (valid) Assert.AreEqual(new Vector2(-172f, -298f), nav.Pin);
            }
            finally
            {
                Object.Destroy(host);
                if (old == null) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, old);
                PlayerPrefs.Save();
            }
        }
    }
}
