using System;
using Game.Core.Settings;

namespace Game.UI.Settings
{
    /// <summary>Polish text table of the PC settings screen (ADR 0270, tabs ADR 0283). One place for every visible string, so a
    /// later localisation table replaces this class without touching the layout. No brand names.</summary>
    public static class PcSettingsTexts
    {
        public const string Title = "USTAWIENIA";
        public const string HintClean = "Zapisz zmiany przyciskiem „Zastosuj”.";
        public const string HintDirty = "Zastosuj lub anuluj zmiany.";
        /// <summary>Help line under the tabs (fixed menu layout, MenuCommandMap).</summary>
        public const string HintKeys = "Q / E lub LB / RB: zakładki · Enter / A: wybór · Esc / B: wróć";
        public const string MenuButton = "Ustawienia";

        // ---- tabs (ADR 0283)
        public static readonly string[] Tabs = { "Grafika", "Sterowanie", "Dźwięk", "Rozgrywka", "Lusterka" };
        public const int TabGraphics = 0, TabControls = 1, TabAudio = 2, TabGameplay = 3, TabMirrors = 4;

        public const string SectionDisplay = "EKRAN";
        public const string SectionGraphics = "GRAFIKA";
        public const string SectionInterface = "INTERFEJS";
        public const string SectionHud = "HUD NA MONITORZE";
        public const string SectionAudio = "GŁOŚNOŚĆ";
        public const string SectionNavigation = "NAWIGACJA";
        public const string SectionControls = "STEROWANIE";
        public const string SectionMirrorWindows = "OKIENKA LUSTEREK";
        public const string SectionMirrorAdjust = "REGULACJA LUSTEREK";

        public const string Resolution = "Rozdzielczość";
        public const string Native = "natywna";
        public const string WindowMode = "Tryb ekranu";
        public static readonly string[] WindowModeLabels = { "w oknie", "bez ramki", "pełny ekran" };
        public const string Vsync = "Synchronizacja pionowa";
        public static readonly string[] OffOn = { "wyłączona", "włączona" };
        public static readonly string[] OffOnPlural = { "wyłączone", "włączone" };
        public const string FpsCap = "Limit klatek";
        public const string FpsNoCap = "bez limitu";
        public const string FpsByVsync = "jak monitor";
        public const string Tier = "Jakość grafiki";
        public static readonly string[] TierLabels = { "auto", "niska", "średnia", "wysoka", "ultra" };
        public static string GraphicsTierLabel(string qualityLevel)
        {
            int i = Array.IndexOf(TierChoices.All, TierChoices.FromQualityLevel(qualityLevel));
            return TierLabels[i > 0 ? i : 0];
        }

        public const string HudScale = "Skala HUD";
        public const string Units = "Jednostki prędkości";
        public const string UnitsMetric = "km/h";
        public const string VolumeMaster = "Głośność ogólna";
        public const string VolumeEngine = "Silnik";
        public const string VolumeAmbient = "Otoczenie";
        public const string VolumeUi = "Sygnały kabiny";
        public static readonly string[] OffOnMasc = { "wyłączony", "włączony" };
        public const string GpsVoice = "Głos nawigacji GPS";
        public const string GpsVoiceNote = "Nawigacja zapowiada manewry. W tym czasie dźwięki silnika i otoczenia cichną.";

        // ---- gameplay / HUD
        public const string SectionTraffic = "RUCH NA DROGACH";
        public const string Traffic = "Inne samochody";
        public const string HudDetail = "Tryb HUD";
        public const string FirstCourseHints = "Podpowiedzi pierwszego kursu";
        public static readonly string[] HudDetailLabels = { "podstawowy", "rozszerzony" };
        public const string HudDetailNote = "Domyślnie tryb HUD przełącza klawisz I.";
        public const string CabHud = "HUD w kabinie";
        public static readonly string[] CabHudLabels = { "auto", "pasek", "tylko ostrzeżenia" };
        public const string CabHudNote = "Auto pokazuje mały pasek na postoju i przy manewrach. Wyłącz go opcją „tylko ostrzeżenia”.";
        public const string TouchControls = "Sterowanie dotykowe";
        public static readonly string[] TouchControlsLabels = { "auto", "zawsze", "nigdy" };

        // ---- controls
        public const string ControlsWheel = "Kierownica, pedały, kamera…";
        public const string ControlsBindings = "Przypisania klawiszy i pada…";
        public const string ControlsBindingsNote = "Przypisania i czułość zapisują się od razu.";
        public const string ControlsNote = "Klawiatura, pad i kierownica działają jednocześnie. Menu ma stały układ: strzałki / krzyżak, Enter / A, Esc / B.";
        public const string ControlsUnavailable = "Ustawienia sterowania otwierasz z menu startowego.";

        // ---- mirrors
        public const string MirrorWindows = "Okienka lusterek";
        public const string MirrorWide = "Dolne okienka (klasa IV)";
        public const string MirrorSize = "Rozmiar";
        public const string MirrorDrop = "Położenie w pionie";
        public const string MirrorInset = "Odstęp od krawędzi";
        public const string MirrorYaw = "Na zewnątrz / do środka";
        public const string MirrorPitch = "W dół / w górę";
        public const string MirrorNote = "Domyślnie okienka lusterek przełącza klawisz L. Regulacja zmienia kąt obu lusterek głównych.";
        public const string SectionDocking = "COFANIE DO RAMPY", DockHelp = "Pomoc przy cofaniu";
        public static readonly string[] DockHelpLabels = { "wyłączona", "samo pole", "instruktor", "+ liczby" };
        public const string DockHelpNote = "Instruktor pokazuje tor i podpowiada skręt. Liczby dodają odległość, odchylenie i kąt.";
        public const string Preview = "Podgląd układu (monitor 16:9)";

        public const string Defaults = "Przywróć domyślne";
        public const string Cancel = "Anuluj";
        public const string Apply = "Zastosuj";

        public const string ConfirmTitle = "Zachować nowy tryb ekranu?";
        public const string ConfirmCountdown = "Powrót do poprzedniego trybu za {0} s.";
        public const string ConfirmKeep = "Zachowaj";
        public const string ConfirmRevert = "Przywróć";
    }
}
