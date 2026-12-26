using System.Globalization;
using Game.Rendering;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// What the start menu lets the owner pick besides the scene: time of day (applies to the routes, which carry
    /// <c>EnvironmentLighting</c>), graphics tier and frame-rate cap. Tier and cap apply and persist at once (they are
    /// the same prefs the launch arguments and the diagnostics overlay use); the time of day persists under
    /// <see cref="PrefLighting"/>. Every change writes a <c>[CONTROLS] menu ...</c> line to logcat.
    /// </summary>
    public sealed class StartMenuOptions
    {
        public const string PrefLighting = "menu.lighting";
        /// <summary>Preset ids understood by <c>EnvironmentLighting.SetPreset</c> (LP_Overcast, LP_LowSun, LP_Dusk, LP_Clear).</summary>
        public static readonly string[] LightingIds = { "overcast", "lowsun", "dusk", "clear" };
        public static readonly string[] LightingLabels = { "Pochmurno", "Niskie słońce", "Zmierzch", "Pogodnie" };

        public int Lighting { get; private set; }
        public string LightingId => LightingIds[Lighting];
        public string Tier => QualityTiers.Current;
        // FramePacing.Map uses -1 for VSync and uncapped. Neither selects a quick cap.
        public int Fps => Application.targetFrameRate;

        public static StartMenuOptions Load()
        {
            var o = new StartMenuOptions();
            // Keep the indices already stored by older versions.
            const int clear = 3;
            int saved = PlayerPrefs.GetInt(PrefLighting, clear);
            o.Lighting = saved >= 0 && saved < LightingIds.Length ? saved : clear;
            return o;
        }

        public void SetLighting(int index)
        {
            Lighting = Mathf.Clamp(index, 0, LightingIds.Length - 1);
            PlayerPrefs.SetInt(PrefLighting, Lighting);
            PlayerPrefs.Save();
            Debug.Log("[CONTROLS] menu light=" + LightingId);
        }

        public bool SetTier(string tier)
        {
            if (!QualityTiers.Apply(tier, persist: true)) return false;
            Debug.Log("[CONTROLS] menu tier=" + QualityTiers.Current);
            Settings.PcSettingsRuntime.NoteTierChanged(QualityTiers.Current);   // ADR 0270: the settings file follows the quick buttons
            return true;
        }

        public void SetFps(int fps)
        {
            QualityTiers.SetTargetFrameRate(fps, persist: true);
            Settings.PcSettingsRuntime.NoteFrameRateChanged(fps);   // ADR 0270 (SetTargetFrameRate also switches vsync off)
            Debug.Log("[CONTROLS] menu fps=" + fps.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>One line with the whole start choice, logged when a scene is started.</summary>
        public string StartLine(string label) =>
            "[CONTROLS] menu-start scene=" + label + " light=" + LightingId + " tier=" + Tier + " fps=" + Fps.ToString(CultureInfo.InvariantCulture);
    }
}
