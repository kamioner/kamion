using System.Globalization;
using System.Linq;
using Game.Controls;
using Game.Core;
using Game.Platform;
using Game.Rendering;
using Game.Telemetry;
using Game.UI;
using Game.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    /// <summary>
    /// Composition root of the Boot scene: creates platform services, applies quality tier and
    /// frame-rate target (launch args → saved prefs → defaults), starts diagnostics sampling and
    /// the overlay. Launch args: Android intent extras (adb shell am start ... -e tier Low -e fps 60)
    /// or desktop "-tier Low -fps 60".
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public const string WorldCSceneName = "WorldC";
        /// <summary>High-content variant (full chunks, LOD0 buildings, 1 m terrain band; ADR 0012). Only in builds made
        /// with -WorldHigh; Low/Medium always use <see cref="WorldCSceneName"/>.</summary>
        public const string WorldCHighSceneName = "WorldC_High";

        /// <summary>The WorldC scene matching the active quality tier (content tier, ADR 0012).</summary>
        public static string WorldCSceneForTier()
        {
            string t = QualityTiers.Current;
            bool high = t == "High" || t == "Ultra";
            return high && Application.CanStreamedLevelBeLoaded(WorldCHighSceneName) ? WorldCHighSceneName : WorldCSceneName;
        }
        [SerializeField] int defaultTargetFps = 30;

        /// <summary>Desktop frame-rate cap when neither a launch argument nor a saved choice exists (ADR 0261). WORKING_VALUE
        /// until the owner names the reference PC (ADR 0260); "-fps N" overrides it (e.g. -fps 1000 for an uncapped measurement).</summary>
        public const int DesktopTargetFps = 60;

        public static bool IsDesktopPlayer(RuntimePlatform p) =>
            p == RuntimePlatform.WindowsPlayer || p == RuntimePlatform.OSXPlayer || p == RuntimePlatform.LinuxPlayer;

        /// <summary>First-launch tier of a desktop player ("High"); null on phones and in the editor (device rules / saved tier).</summary>
        public static string DesktopDefaultTier(RuntimePlatform p) => IsDesktopPlayer(p) ? "High" : null;

        public static int DesktopDefaultFps(RuntimePlatform p, int mobileDefault) => IsDesktopPlayer(p) ? DesktopTargetFps : mobileDefault;
        [SerializeField] bool showOverlay = true;

        public IPlatformServices Platform { get; private set; }
        string m_PendingScene;

        void Start()
        {
            if (string.IsNullOrEmpty(m_PendingScene)) return;
            Debug.Log($"[BOOT] launch argument scene={m_PendingScene}");
            SceneManager.LoadScene(m_PendingScene);
        }

        void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Platform = PlatformServices.Create();

            string tierArg = Platform.GetLaunchArgument("tier");
            string desktopTier = DesktopDefaultTier(Application.platform);
            bool tierFromArg = QualityTiers.Apply(tierArg);
            if (tierFromArg || QualityTiers.Apply(QualityTiers.SavedTier)) { }
            else if (desktopTier != null)
            {
                // Desktop player (ADR 0261, ADR 0269): the device rules are a phone GPU list; the PC tier comes from the
                // VRAM / RAM / GPU class (D74), at most High (desktopTier), not saved. QualityTiers.Apply adds the PC values.
                var hw = PcGraphicsTiers.DetectHardware();
                var pcTier = PcGraphicsTiers.DefaultFor(hw, out string why);
                if (!PcGraphicsTiers.Apply(pcTier)) QualityTiers.Apply(desktopTier);
                Debug.Log($"[BOOT] desktop default tier {QualityTiers.Current}: {why} (gpu='{hw.gpuName}' vram={hw.vramMb}MB ram={hw.systemRamMb}MB)");
            }
            else
            {
                // First launch: tier by device class (data in QualityProfile.deviceRules; not saved, so a rule update
                // reaches players who never chose a tier themselves).
                var qp = QualityProfile.Load();
                if (qp != null)
                {
                    string auto = qp.TierForDevice(SystemInfo.graphicsDeviceName, SystemInfo.deviceModel, SystemInfo.systemMemorySize, out string why);
                    QualityTiers.Apply(auto);
                    Debug.Log($"[BOOT] auto tier {auto}: {why}");
                }
            }

            // ADR 0152 diagnostics: per-frame camera pose CSV (camlog=1) and the old head-spring integration for A/B (cam_legacy=1).
            Game.Cameras.CameraRig.LegacyHeadIntegration = Platform.GetLaunchArgument("cam_legacy") == "1";
            if (Platform.GetLaunchArgument("camlog") == "1")
            {
                string dir = System.IO.Path.Combine(Game.Core.GameDataPath.Root, "diag");
                System.IO.Directory.CreateDirectory(dir);
                Game.Cameras.CameraRig.PoseLogPath = System.IO.Path.Combine(dir, "campose.csv");
                Debug.Log($"[CAM] pose log {Game.Cameras.CameraRig.PoseLogPath} legacyHead={Game.Cameras.CameraRig.LegacyHeadIntegration}");
            }

            string rq = RenderOverrides.Parse(Platform.GetLaunchArgument);
            if (rq != null) Debug.Log("[BOOT] render overrides (profiling): " + rq);

            int fps = DesktopDefaultFps(Application.platform, defaultTargetFps);
            bool fpsFromArg = int.TryParse(Platform.GetLaunchArgument("fps"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int argFps) && argFps > 0;
            if (fpsFromArg)
                fps = argFps;
            else if (QualityTiers.SavedFrameRate > 0)
                fps = QualityTiers.SavedFrameRate;
            QualityTiers.SetTargetFrameRate(fps);
            // ADR 0270: PC settings file (display, vsync / cap, tier, volumes, HUD scale). Desktop player only for display,
            // tier and pacing; -tier / -fps still win for this run (measurements, ADR 0261).
            Game.UI.Settings.PcSettingsRuntime.ApplyAtStartup(tierFromArg, fpsFromArg);
            AdaptiveFrameDriver.ThermalStatusProvider = Platform.GetThermalStatus;   // ADR 0046 thermal fallback

            var build = BuildInfo.Current;
            Debug.Log($"[BOOT] Kamion {build.ShortLabel} content={(build.ContentHash.Length > 0 ? build.ContentHash : "none")} unity={build.unityVersion} platform={Platform.Name} " +
                      $"device='{SystemInfo.deviceModel}' gpu='{SystemInfo.graphicsDeviceName}' api='{SystemInfo.graphicsDeviceVersion}' " +
                      $"ram={SystemInfo.systemMemorySize}MB screen={Screen.width}x{Screen.height} tier={QualityTiers.Current} targetFps={fps}");

            var sampler = gameObject.AddComponent<DiagnosticsSampler>();
            sampler.Initialize(Platform);
            Debug.Log($"[BOOT] diagnostics output: {sampler.OutputDirectory}");

            if (showOverlay)
            {
                var cam = Camera.main;
                var overlay = DiagnosticsOverlay.Create(cam, Platform, sampler);
                overlay.transform.SetParent(transform, false);
            }

            // The imported world (WorldC) is in the build only when it was generated (scripts/import-region.ps1).
            var options = StartMenuOptions.Load();
            var entries = new System.Collections.Generic.List<(string, System.Action)>
            {
                ("Plac testowy", () => SceneManager.LoadScene(DrivingLabLayout.SceneName)),
            };
            if (Application.CanStreamedLevelBeLoaded(WorldCSceneName))
            {
                // Same values as the launch arguments route_s / route_end (consumed by DrivingLabBootstrap in WorldC).
                // Labels name streets and generic places only, never a company or a commercial site (CLAUDE.md rule 8,
                // BRAND-SWEEP-S20 #3: the depot start used to carry the name of the logistics park).
                entries.Add(("Trasa G3-A — baza, brama, Bieżeństwa", () =>
                {
                    StartRequest.Set("G3-A", StartRequest.G3AStartS, StartRequest.G3AEndS, options.LightingId);
                    SceneManager.LoadScene(WorldCSceneForTier());
                }));
                entries.Add(("Trasa G3-B — Andersa, rondo Putry", () =>
                {
                    StartRequest.Set("G3-B", StartRequest.G3BStartS, StartRequest.G3BEndS, options.LightingId);
                    SceneManager.LoadScene(WorldCSceneForTier());
                }));
            }
            // Region starts (ADR 0229): every catalog region; the ones whose scene is not in this APK are greyed out.
            m_Catalog = RegionCatalog.Load();
            AddFirstCourse(entries, m_Catalog, options);
            var regions = BuildRegionChoices(m_Catalog, options);
            ControlSettings.Load().Log("boot");
            // Evidence runs (int-ui-s23): -ui_touch / -ui_hud / -ui_mirror / -ui_settings_tab, session only, never stored.
            Game.UI.UiCaptureArgs.Apply(Platform.GetLaunchArgument);
            m_Menu = BootMenu.Create(Camera.main, options, entries, OpenControlSettings, OpenAbout, regions,
                Application.isMobilePlatform ? null : (System.Action)OpenPcSettings);
            m_Menu.transform.SetParent(transform, false);
            // ADR 0277: a region start that found no free place for the combination came back here; say why, once.
            string failure = StartRequest.ConsumeStartFailure();
            if (!string.IsNullOrEmpty(failure))
            {
                m_Menu.ShowNotice(failure);
                Debug.LogWarning("[START] start menu notice: start failed, no free place (ADR 0277)");
            }
            Debug.Log("[CONTROLS] menu shown light=" + options.LightingId + " tier=" + options.Tier + " fps=" + options.Fps);

            // Launch argument "scene" (adb: -e scene DrivingLab) jumps straight into a scene; the remaining
            // arguments (autopilot, speed) are read by that scene's bootstrap.
            // Both are one-shot per process (int-h3-s23, review H3 P1-141-1): the platform reads the arguments again on every
            // Boot load, so without the guard a failed -scene start (ADR 0277 → Boot) reloads the region forever and "Menu"
            // after a Kamion-<region>.cmd start jumps straight back; DesktopAutoShot (DontDestroyOnLoad) would be duplicated.
            if (TakeLaunchArguments())
            {
                DesktopAutoShot.StartFromArguments(Platform.GetLaunchArgument);   // shot=<png> shot_t=<s> quit_t=<s> (ADR 0261 evidence run)
                if (Game.UI.UiCaptureArgs.SettingsTab >= 0 && !Application.isMobilePlatform)
                {
                    OpenPcSettings();
                    m_PcSettings.ShowTab(Game.UI.UiCaptureArgs.SettingsTab);
                }
                string scene = Platform.GetLaunchArgument("scene");
                if (!string.IsNullOrEmpty(scene)) m_PendingScene = scene == WorldCSceneName ? WorldCSceneForTier() : LaunchSceneFor(scene);
            }
            else if (!string.IsNullOrEmpty(Platform.GetLaunchArgument("scene")))
                Debug.Log("[BOOT] launch argument scene already used this run: staying in the menu");
        }

        static bool s_LaunchArgumentsUsed;

        /// <summary>
        /// True only for the first Boot of the process: the one-shot launch actions (scene=, shot=/quit_t=) run once, later
        /// returns to Boot (menu button, failed start, ADR 0277) show the menu. Reset only at process start
        /// (<see cref="ResetLaunchArguments"/>, also with domain reload off in the editor).
        /// </summary>
        public static bool TakeLaunchArguments()
        {
            if (s_LaunchArgumentsUsed) return false;
            s_LaunchArgumentsUsed = true;
            return true;
        }

        /// <summary>Process start (and tests): the launch arguments are unused again.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetLaunchArguments() => s_LaunchArgumentsUsed = false;

        RegionCatalog m_Catalog;

        /// <summary>Launch argument scene=&lt;region id or alias&gt; (adb -e scene knyszyn) loads that region's scene for the
        /// active tier; any other value is a scene name as before.</summary>
        string LaunchSceneFor(string scene)
        {
            string id = m_Catalog?.ResolveId(scene);
            return id != null ? RegionSceneForTier(id) : scene;
        }

        /// <summary>The scene of a region matching the active quality tier: High content when shipped (ADR 0012), else Low.</summary>
        public static string RegionSceneForTier(string region)
        {
            string high = RegionScenes.SceneNameFor(region, RegionScenes.HighTier);
            return RegionScenes.UsesHighContent(QualityTiers.Current) && Application.CanStreamedLevelBeLoaded(high)
                ? high : RegionScenes.SceneNameFor(region);
        }

        /// <summary>A new player sees "Pierwszy kurs" first (selected, so Enter starts it). Everyone else keeps the old menu.</summary>
        static void AddFirstCourse(System.Collections.Generic.List<(string, System.Action)> entries, RegionCatalog catalog, StartMenuOptions options)
        {
            string start = FirstCourseCoach.StartCourse?.tiles[0];
            var region = catalog?.regions.FirstOrDefault(r => r.id == start);
            if (region == null || !Application.CanStreamedLevelBeLoaded(RegionScenes.SceneNameFor(region.id))) return;
            string label = FirstCourseCoach.MenuLabel();
            if (label == null) return;
            entries.Insert(0, (label, () =>
            {
                StartRequest.SetFirstCourse(region.id, options.LightingId);
                SceneManager.LoadScene(RegionSceneForTier(region.id));
            }));
        }

        static System.Collections.Generic.List<BootRegionChoice> BuildRegionChoices(RegionCatalog catalog, StartMenuOptions options)
        {
            var list = new System.Collections.Generic.List<BootRegionChoice>();
            if (catalog == null) return list;
            var ci = CultureInfo.InvariantCulture;
            var ordered = catalog.regions.OrderBy(r => r.stage).GroupBy(r => r.MenuGroup).SelectMany(group => group);
            foreach (var r in ordered)
            {
                string id = r.id, label = r.label;
                bool inBuild = Application.CanStreamedLevelBeLoaded(RegionScenes.SceneNameFor(id));
                float s = RegionStart.ClampStartS(r.startS, r.routeLengthM);
                string km = (r.routeLengthM / 1000f).ToString("0.0", ci).Replace('.', ',');
                string place = string.IsNullOrEmpty(r.description) ? r.group : r.description;
                string detail = inBuild ? $"{place} · {km} km" : place;
                // ADR 0231 §5a: a corner tile has no start behind its entry closure - listed, but not selectable
                list.Add(new BootRegionChoice(id, label, detail, inBuild, () =>
                {
                    StartRequest.SetRegion("region " + id, id, s, options.LightingId);
                    SceneManager.LoadScene(RegionSceneForTier(id));
                }, r.MenuGroup, noStart: inBuild && r.noStart));
            }
            return list;
        }

        ControlSettingsPanel m_Settings;
        AboutPanel m_About;
        BootMenu m_Menu;

        public BootMenu Menu => m_Menu;

        void OpenControlSettings()
        {
            if (m_Settings != null) return;
            m_Settings = ControlSettingsPanel.Create(null, ControlSettings.Load(), null, null);
            m_Settings.transform.SetParent(transform, false);
        }

        Game.UI.Settings.PcSettingsPanel m_PcSettings;

        /// <summary>"Ekran, grafika, dźwięk" (ADR 0270): PC settings screen.</summary>
        void OpenPcSettings()
        {
            if (m_PcSettings != null) return;
            m_PcSettings = Game.UI.Settings.PcSettingsPanel.Create(null, () => m_Menu?.RefreshNow());
            m_PcSettings.transform.SetParent(transform, false);
        }

        /// <summary>"Informacje": attributions and licence texts (Resources/About/attributions.txt; LICENSES-AUDIT-S20 R-P0-1).</summary>
        void OpenAbout()
        {
            if (m_About != null) return;
            m_About = AboutPanel.Create(null, null);
            m_About.transform.SetParent(transform, false);
        }
    }
}
