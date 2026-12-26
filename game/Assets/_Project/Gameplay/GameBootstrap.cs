using System.Globalization;
using System.Linq;
using Game.Controls;
using Game.Core;
using Game.Platform;
using Game.Rendering;
using Game.Telemetry;
using Game.UI;
using Game.UI.Skins.MainMenu;
using Game.World;
using UnityEngine;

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
        string m_PendingScene, m_PendingRegion, m_PendingPlace;

        void Start()
        {
            if (string.IsNullOrEmpty(m_PendingScene)) return;
            Debug.Log($"[BOOT] launch argument scene={m_PendingScene}");
            GameLoader.Load(m_PendingScene, m_PendingPlace, m_PendingRegion);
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
                ("Plac testowy", () => GameLoader.Load(DrivingLabLayout.SceneName, "Plac testowy")),
            };
            if (Application.CanStreamedLevelBeLoaded(WorldCSceneName))
            {
                // Same values as the launch arguments route_s / route_end (consumed by DrivingLabBootstrap in WorldC).
                // Labels name streets and generic places only, never a company or a commercial site (CLAUDE.md rule 8,
                // BRAND-SWEEP-S20 #3: the depot start used to carry the name of the logistics park).
                entries.Add(("Trasa G3-A — baza, brama, Bieżeństwa", () =>
                {
                    StartRequest.Set("G3-A", StartRequest.G3AStartS, StartRequest.G3AEndS, options.LightingId);
                    GameLoader.Load(WorldCSceneForTier(), "Baza, brama, Bieżeństwa", RegionScenes.RegionC);
                }));
                entries.Add(("Trasa G3-B — Andersa, rondo Putry", () =>
                {
                    StartRequest.Set("G3-B", StartRequest.G3BStartS, StartRequest.G3BEndS, options.LightingId);
                    GameLoader.Load(WorldCSceneForTier(), "Andersa, rondo Putry", RegionScenes.RegionC);
                }));
            }
            // Region starts (ADR 0229): every catalog region; the ones whose scene is not in this APK are greyed out.
            m_Catalog = RegionCatalog.Load();
            var regions = BuildRegionChoices(m_Catalog, options);
            ControlSettings.Load().Log("boot");
            // Evidence runs (int-ui-s23): -ui_touch / -ui_hud / -ui_mirror / -ui_settings_tab, session only, never stored.
            Game.UI.UiCaptureArgs.Apply(Platform.GetLaunchArgument);
            m_Options = options;
            m_Entries = entries;
            m_Regions = regions;
            m_Session = new MainMenuSession(regions, options,
                id => GameLoader.Load(RegionSceneForTier(id), Game.UI.Skins.PlaceCatalog.Current.Place(id), id),
                () => GameLoader.Load(DrivingLabLayout.SceneName, "Plac manewrowy"));
            // ADR 0277: a region start that found no free place for the combination came back here; say why, once.
            m_Notice = StartRequest.ConsumeStartFailure();
            if (!string.IsNullOrEmpty(m_Notice)) Debug.LogWarning("[START] start menu notice: start failed, no free place (ADR 0277)");
            OpenMainMenu();
            if (Platform.GetLaunchArgument("creator_menu") == "1") OpenCreatorMenu();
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
                if (!string.IsNullOrEmpty(scene))
                {
                    m_PendingScene = scene == WorldCSceneName ? WorldCSceneForTier() : LaunchSceneFor(scene);
                    m_PendingRegion = scene == WorldCSceneName ? RegionScenes.RegionC : m_Catalog?.ResolveId(scene) ?? "";
                    m_PendingPlace = m_Catalog?.Find(m_PendingRegion)?.label ?? "";
                }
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
                    GameLoader.Load(RegionSceneForTier(id), label, id);
                }, r.MenuGroup, noStart: inBuild && r.noStart));
            }
            return list;
        }

        ControlSettingsPanel m_Settings;
        AboutPanel m_About;
        BootMenu m_Menu;
        MainMenuScreen m_Main;
        MainMenuSession m_Session;
        StartMenuOptions m_Options;
        System.Collections.Generic.List<(string, System.Action)> m_Entries;
        System.Collections.Generic.List<BootRegionChoice> m_Regions;
        string m_Notice;

        /// <summary>The creator menu (region picker, test yard, lighting, tier, frame cap); null while it is closed.</summary>
        public BootMenu Menu => m_Menu;
        /// <summary>The main menu of the player; null while the creator menu is open.</summary>
        public MainMenuScreen MainMenu => m_Main;

        void OpenMainMenu()
        {
            System.Action settings = Application.isMobilePlatform ? OpenControlSettings : (System.Action)OpenPcSettings;
            var model = m_Session.Build(settings, OpenAbout, Quit, CloseMainMenu);
            if (!string.IsNullOrEmpty(m_Notice)) model.ShowNotice(m_Notice);
            m_Main = MainMenuScreen.Create(model);
            m_Main.transform.SetParent(transform, false);
        }

        // Update opens it again with the new state.
        void CloseMainMenu()
        {
            if (m_Main == null) return;
            m_Main.gameObject.SetActive(false);
            Destroy(m_Main.gameObject);
            m_Main = null;
        }

        /// <summary>Hidden tools for the makers: F9 in the main menu or the launch argument -creator_menu 1.</summary>
        public BootMenu OpenCreatorMenu()
        {
            if (m_Menu != null) return m_Menu;
            CloseMainMenu();
            m_Menu = BootMenu.Create(Camera.main, m_Options, m_Entries, OpenControlSettings, OpenAbout, m_Regions,
                Application.isMobilePlatform ? null : (System.Action)OpenPcSettings);
            m_Menu.transform.SetParent(transform, false);
            m_Menu.ShowNotice(string.IsNullOrEmpty(m_Notice) ? "Menu twórców. F9 lub Esc: wróć do menu gry." : m_Notice);
            Debug.Log("[MENU] creator menu open");
            return m_Menu;
        }

        void Update()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            bool toggle = keys != null && keys.f9Key.wasPressedThisFrame;
            bool panel = m_Settings != null || m_PcSettings != null || m_About != null;
            if (m_Menu != null)
            {
                if (!panel && (toggle || (keys != null && keys.escapeKey.wasPressedThisFrame))) Destroy(m_Menu.gameObject);
                return;
            }
            if (m_Main == null) OpenMainMenu();
            else if (toggle && !panel) OpenCreatorMenu();
            else m_Main.SetCovered(panel);
        }

        static void Quit()
        {
            Debug.Log("[MENU] quit");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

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
            // Create builds the last tab immediately, including its wheel settings button.
            Game.UI.Settings.PcSettingsPanel.OpenControlSettings = OpenControlSettings;
            m_PcSettings = Game.UI.Settings.PcSettingsPanel.Create(null, () =>
            {
                ReleaseSettings();
                if (m_Menu != null) m_Menu.RefreshNow();
            });
            m_PcSettings.transform.SetParent(transform, false);
        }

        void ReleaseSettings()
        {
            if (ReferenceEquals(Game.UI.Settings.PcSettingsPanel.OpenControlSettings?.Target, this))
                Game.UI.Settings.PcSettingsPanel.OpenControlSettings = null;
        }

        void OnDestroy() => ReleaseSettings();

        /// <summary>"Informacje": attributions and licence texts (Resources/About/attributions.txt; LICENSES-AUDIT-S20 R-P0-1).</summary>
        void OpenAbout()
        {
            if (m_About != null) return;
            m_About = AboutPanel.Create(null, null);
            m_About.transform.SetParent(transform, false);
        }
    }
}
