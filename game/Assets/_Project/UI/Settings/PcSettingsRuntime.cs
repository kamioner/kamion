using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Settings;
using Game.Rendering;
using UnityEngine;

namespace Game.UI.Settings
{
    /// <summary>
    /// Runtime side of the PC settings (ADR 0270): owns the store, applies a <see cref="PcSettingsData"/> to Unity
    /// (Screen, QualitySettings / Application frame pacing, tier, AudioListener + <see cref="AudioMixLevels"/>, HUD scale
    /// key) and keeps the file in sync when the start-menu quick buttons change tier / fps. Startup and menu only.
    /// Display, tier and frame pacing are applied only in a desktop player (phones keep their own tier rules and 30/60 fps;
    /// the editor keeps the editor window). Volumes and HUD scale apply everywhere.
    /// </summary>
    public static class PcSettingsRuntime
    {
        /// <summary>Quality level "auto" stands for on this machine: the hardware default of ADR 0269 (D74; VRAM / RAM / GPU
        /// class, at most High). Used for the menu label and when "auto" is chosen in the menu; never saved
        /// (<see cref="PcTierChoice"/>, review #136 P1-1).</summary>
        public static System.Func<string> AutoTier = () => PcTierChoice.AutoTierName();

        static PcSettingsStore s_Store;
        static PcSettingsData s_Current;
        static bool s_DisplayApplied;
        static PcSettingsLoadReport.Origin s_LoadedFrom = PcSettingsLoadReport.Origin.Defaults;

        public static PcSettingsStore Store => s_Store ??= new PcSettingsStore(Game.Core.GameDataPath.Root, new PlayerPrefsLegacySource());

        /// <summary>The applied (= saved) settings; loaded on first access.</summary>
        public static PcSettingsData Current
        {
            get
            {
                if (s_Current == null)
                {
                    s_Current = Store.Load(out var report);
                    s_LoadedFrom = report.Source;
                    Debug.Log("[SETTINGS] pc load " + report + " path=" + Store.FilePath);
                }
                return s_Current;
            }
        }

        public static bool IsDesktopPlayer =>
            Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer ||
            Application.platform == RuntimePlatform.LinuxPlayer;

        static bool s_TierFromArgument;
        static bool s_FpsFromArgument;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Store = null;
            s_Current = null;
            s_DisplayApplied = false;
            s_LoadedFrom = PcSettingsLoadReport.Origin.Defaults;
            s_TierFromArgument = false;
            s_FpsFromArgument = false;
        }

        /// <summary>Called once by GameBootstrap after its own tier / fps choice. A launch argument (<c>-tier</c>, <c>-fps</c>)
        /// wins over the file for this run (measurements, ADR 0261), without changing the file.</summary>
        public static void ApplyAtStartup(bool tierFromArgument, bool fpsFromArgument)
        {
            var s = Current;
            bool desktop = IsDesktopPlayer;
            s_TierFromArgument = tierFromArgument;
            s_FpsFromArgument = fpsFromArgument;
            bool fromFile = s_LoadedFrom == PcSettingsLoadReport.Origin.File || s_LoadedFrom == PcSettingsLoadReport.Origin.Backup;
            // Once per process: the Boot scene is loaded again when the player returns to the menu (no window flicker).
            if (desktop && !s_DisplayApplied && StartupDisplayPolicy.ShouldApply(fromFile, System.Environment.GetCommandLineArgs())) ApplyDisplay(s.display);
            s_DisplayApplied = true;
            if (desktop && !fpsFromArgument) ApplyFramePacing(s);
            // "auto" keeps the tier GameBootstrap just picked (saved explicit choice or the hardware default) and saves nothing.
            if (desktop && !tierFromArgument) ApplyTier(s.graphicsTier, startup: true);
            ApplyAudio(s.volumes);
            ApplyHudScale(s.hudScale);
            Debug.Log("[SETTINGS] pc apply startup desktop=" + desktop + " " + Describe(s));
        }

        // An unrelated edit must not replace the launch tier with the stored preference.
        static bool ShouldApplyTierOnCommit(bool forced, string previous, string pending) =>
            !forced || previous != pending;

        static bool ShouldApplyPacingOnCommit(bool forced, PcSettingsData previous, PcSettingsData pending) =>
            !forced || previous.vsync != pending.vsync || previous.fpsCap != pending.fpsCap;

        /// <summary>Saves the settings and applies options other than the display mode.</summary>
        public static void Commit(PcSettingsData s)
        {
            s = s.Clone().Sanitize();
            bool applyPacing = ShouldApplyPacingOnCommit(s_FpsFromArgument, Current, s);
            bool applyTier = ShouldApplyTierOnCommit(s_TierFromArgument, Current.graphicsTier, s.graphicsTier);
            SaveOnly(s);
            s_Current = s;
            bool desktop = IsDesktopPlayer;
            if (desktop)
            {
                if (applyTier) ApplyTier(s.graphicsTier, startup: false);
                if (applyPacing)
                {
                    s_FpsFromArgument = false;
                    ApplyFramePacing(s);
                }
            }
            else if (Application.isEditor)
            {
                // Review #136 P2-3: in the editor QualitySettings.vSyncCount and the quality level are fields of
                // ProjectSettings/QualitySettings.asset and would stay modified after Play. Only the frame cap is applied
                // (Application.targetFrameRate is not a project setting); vsync and tier take effect in a desktop player.
                FramePacing.Map(s.vsync, s.fpsCap, out _, out int target);
                Application.targetFrameRate = target;
            }
            ApplyAudio(s.volumes);
            ApplyHudScale(s.hudScale);
            Debug.Log("[SETTINGS] pc commit " + Describe(s));
        }

        /// <summary>Start-menu quick buttons (StartMenuOptions) changed the tier: keep the file in step.</summary>
        public static void NoteTierChanged(string qualityLevelName)
        {
            string id = TierChoices.FromQualityLevel(qualityLevelName);
            if (id == null || Current.graphicsTier == id) return;
            var s = Current.Clone(); s.graphicsTier = id;
            SaveOnly(s);
        }

        /// <summary>Start-menu quick buttons changed the frame cap (QualityTiers.SetTargetFrameRate switches vsync off).</summary>
        public static void NoteFrameRateChanged(int fps)
        {
            s_FpsFromArgument = false;
            FramePacing.FromRuntime(0, fps, Current.fpsCap, out bool vsync, out int cap);
            if (Current.vsync == vsync && Current.fpsCap == cap) return;
            var s = Current.Clone(); s.vsync = vsync; s.fpsCap = cap;
            SaveOnly(s);
        }

        static bool SaveOnly(PcSettingsData s)
        {
            try
            {
                Store.Save(s);
                s_Current = s.Sanitize();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SETTINGS] pc save failed: " + e.Message);
                return false;
            }
        }

        internal static DisplayPreview BeginDisplayPreview(PcSettingsData pending) =>
            DisplayPreview.Begin(pending, Current.display, Commit, PreviewWindow);

        internal sealed class DisplayPreview
        {
            readonly PcDisplaySettings m_Requested;
            readonly Action m_RestoreWindow;

            DisplayPreview(PcDisplaySettings requested, Action restoreWindow)
            {
                m_Requested = requested;
                m_RestoreWindow = restoreWindow;
            }

            internal static DisplayPreview Begin(PcSettingsData pending, PcDisplaySettings confirmed,
                Action<PcSettingsData> commit, Func<PcDisplaySettings, Action> previewWindow)
            {
                var accepted = pending.Clone();
                accepted.display = confirmed.Clone();
                commit(accepted);
                var requested = pending.display.Clone();
                return new DisplayPreview(requested, previewWindow(requested));
            }

            internal bool TryKeep()
            {
                // Other menu actions may have updated the settings during the preview.
                var settings = Current.Clone();
                settings.display = m_Requested.Clone();
                return SaveOnly(settings);
            }

            internal void Revert() => m_RestoreWindow();
        }

        // ------------------------------------------------------------------ apply

        public static FullScreenMode ToUnity(string mode) =>
            mode == WindowModes.Windowed ? FullScreenMode.Windowed :
            mode == WindowModes.Exclusive ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;

        /// <summary>Monitor modes for the menu, de-duplicated and sorted (<see cref="ResolutionList"/>).</summary>
        public static List<DisplayMode> AvailableModes()
        {
            var raw = new List<DisplayMode>();
            foreach (var r in Screen.resolutions)
                raw.Add(new DisplayMode(r.width, r.height, r.refreshRateRatio.numerator, r.refreshRateRatio.denominator));
            var list = ResolutionList.Build(raw);
            if (list.Count == 0)   // editor / unusual drivers: offer at least the current mode
            {
                var c = Screen.currentResolution;
                list.Add(new DisplayMode(c.width, c.height, c.refreshRateRatio.numerator, c.refreshRateRatio.denominator));
            }
            return list;
        }

        static Action PreviewWindow(PcDisplaySettings requested)
        {
            int width = Screen.width, height = Screen.height;
            var mode = Screen.fullScreenMode;
            var refresh = Screen.currentResolution.refreshRateRatio;
            ApplyDisplay(requested);
            // Restore the running window exactly, including modes and sizes imposed by the command line.
            return () => SetResolution(width, height, mode, refresh);
        }

        public static void ApplyDisplay(PcDisplaySettings d)
        {
            bool d3d12 = SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D12;
            string effective = ExclusiveFullscreenPolicy.Effective(d.mode, d3d12, System.Environment.GetCommandLineArgs());
            if (effective != d.mode)
                Debug.Log("[SETTINGS] display mode " + d.mode + " -> " + effective + " on Direct3D 12 (crash-diag-s23: Present 887a0001 in exclusive full screen; " +
                          ExclusiveFullscreenPolicy.AllowArgument + " to test)");
            var mode = ToUnity(effective);
            int w = d.width, h = d.height;
            if (d.UsesNativeResolution)
            {
                // Native = the desktop mode of the monitor the window is on (Screen.currentResolution in a window = desktop).
                var main = Screen.mainWindowDisplayInfo;
                w = main.width > 0 ? main.width : Screen.currentResolution.width;
                h = main.height > 0 ? main.height : Screen.currentResolution.height;
            }
            if (w <= 0 || h <= 0) return;
            var refresh = d.refreshNumerator > 0 && d.refreshDenominator > 0
                ? new RefreshRate { numerator = (uint)d.refreshNumerator, denominator = (uint)d.refreshDenominator }
                : default;
            SetResolution(w, h, mode, refresh);
            Debug.Log("[SETTINGS] display " + w + "x" + h + " " + effective + " refresh=" + d.RefreshHz.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        }

        static void SetResolution(int width, int height, FullScreenMode mode, RefreshRate refresh)
        {
            if (mode == FullScreenMode.ExclusiveFullScreen && refresh.numerator > 0 && refresh.denominator > 0)
                Screen.SetResolution(width, height, mode, refresh);
            else
                Screen.SetResolution(width, height, mode);
        }

        public static void ApplyFramePacing(PcSettingsData s)
        {
            FramePacing.Map(s.vsync, s.fpsCap, out int vsc, out int target);
            QualitySettings.vSyncCount = vsc;
            Application.targetFrameRate = target;
        }

        /// <summary>
        /// Applies the tier choice of the settings (<see cref="PcTierChoice"/>). "auto" is never saved: at startup it does
        /// nothing (GameBootstrap's pick stays), from the menu it forgets the saved tier and applies the hardware default.
        /// An explicit tier is applied and saved (the key the start menu and <c>-tier</c> use).
        /// </summary>
        public static void ApplyTier(string tierChoice, bool startup)
        {
            bool auto = tierChoice == TierChoices.Auto;
            string level = auto ? null : TierChoices.ToQualityLevel(tierChoice);
            if (!auto && string.IsNullOrEmpty(level)) return;   // unknown id (Sanitize normally prevents it)
            if (startup) { PcTierChoice.ApplyAtStartup(level); return; }
            if (!PcTierChoice.ApplyFromMenu(level, PcGraphicsTiers.DetectHardware())) Debug.LogWarning("[SETTINGS] unknown tier " + tierChoice);
        }

        public static void ApplyAudio(PcVolumeSettings v)
        {
            AudioMixLevels.Set(v.master, v.engine, v.ambient, v.ui);
            AudioMixLevels.SetGpsVoice(v.gpsVoice);
            AudioListener.volume = AudioMixLevels.Master;
        }

        /// <summary>HUD scale goes through <see cref="Game.Controls.UiPreferences.HudScale"/> (ADR 0265, review #136 P2-1): it
        /// owns the PlayerPrefs key <c>ui.hudScale</c> (= <see cref="PcSettingsJson.HudScaleKey"/>), sanitises, saves only
        /// on a change and bumps its version, so the HUD and menus lay out again at once (no restart).</summary>
        public static void ApplyHudScale(float scale)
        {
            Game.Controls.UiPreferences.HudScale = scale;
        }

        /// <summary>The control-settings screen changed the HUD scale (its own row, ADR 0265): keep the file in step, so
        /// the next start does not put the old value back (review #136 P2-1: one value, two screens).</summary>
        public static void NoteHudScaleChanged(float scale)
        {
            if (Mathf.Approximately(Current.hudScale, scale)) return;
            var s = Current.Clone(); s.hudScale = scale;
            SaveOnly(s);
        }

        static string Describe(PcSettingsData s)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return "mode=" + s.display.mode + " size=" + s.display.width + "x" + s.display.height + " vsync=" + s.vsync + " cap=" + s.fpsCap +
                   " tier=" + s.graphicsTier + " hud=" + s.hudScale.ToString("0.##", ci) + " units=" + s.speedUnits +
                   " vol=" + s.volumes.master.ToString("0.##", ci) + "/" + s.volumes.engine.ToString("0.##", ci) + "/" +
                   s.volumes.ambient.ToString("0.##", ci) + "/" + s.volumes.ui.ToString("0.##", ci) + " gps=" + s.volumes.gpsVoice;
        }
    }
}
