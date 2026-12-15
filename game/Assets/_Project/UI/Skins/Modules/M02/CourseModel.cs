using System;
using Game.Core;
using Game.Core.Settings;
using Game.UI.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI.Skins.M02
{
    // One instance per open screen. Host callbacks return true only on success.
    public sealed class CourseModel
    {
        public readonly string View;
        public readonly string[] Fields;
        public readonly string Primary, Secondary;
        public readonly string[] Values;
        public string Notice { get; private set; }
        public bool Ready { get; private set; }
        public bool SecondaryReady { get; private set; }
        readonly DisplayConfirmTimer timer = new DisplayConfirmTimer();
        Func<bool> run, alternative;
        Action restore;

        CourseModel(string view, string fields, string primary, string secondary, params string[] values)
        {
            View = view;
            Fields = fields.Split(' ');
            Primary = primary;
            Secondary = secondary;
            Values = values;
            Notice = "Brak danych";
        }

        public static CourseModel Save(DriveCheckpoint point, string time, string rig, bool occupied,
            Func<DriveCheckpoint, bool, bool> write)
        {
            var m = new CourseModel("zapis", "czas region zestaw", "zapisz", "potwierdz-nadpisanie",
                time, point?.regionId, rig);
            if (point == null || !point.IsValid || write == null) return m;
            m.Ready = true;
            m.Notice = occupied ? "Miejsce zajęte" : "Wolne miejsce";
            m.run = () => write(point, false);
            if (occupied) m.alternative = () => write(point, true);
            return m;
        }

        public static CourseModel Load(DriveCheckpoint point, Func<string, bool> installed,
            Func<DriveCheckpoint, bool> resume, Func<bool> home)
        {
            bool valid = point != null && point.IsValid;
            bool available = valid && installed != null && installed(point.regionId);
            var m = new CourseModel("wczytanie", "wersja punkt brak-regionu", "wczytaj", "wroc-do-bazy",
                point?.version.ToString(), point?.roadId, !valid ? null :
                available ? point.regionId : "Brak regionu • " + point.regionId);
            m.Ready = available && resume != null;
            m.SecondaryReady = home != null;
            m.run = () => resume(point);
            m.alternative = home;
            m.Notice = point == null ? "Brak zapisu" : !valid ? "Nieobsługiwany zapis" :
                available ? point.tripId : "Zainstaluj region lub wróć do bazy";
            return m;
        }

        // Bind to the active action after InputBindingsStore overrides have been applied.
        public static CourseModel Lesson(string step, InputAction action, Func<bool> next, Func<bool> skip)
            => LessonText(step, action?.GetBindingDisplayString(), next, skip);

        public static CourseModel LessonText(string step, string binding, Func<bool> next, Func<bool> skip)
        {
            var m = new CourseModel("pierwsza-jazda", "kroki przypisania", "dalej", "pomin", step, binding);
            m.Ready = !string.IsNullOrWhiteSpace(step) && next != null;
            m.SecondaryReady = skip != null;
            m.run = next;
            m.alternative = skip;
            if (m.Ready) m.Notice = "Plac manewrowy";
            return m;
        }

        public static CourseModel Graphics(PcSettingsData pending)
        {
            var copy = pending?.Clone().Sanitize();
            return Graphics(copy, Screen.mainWindowDisplayInfo.name, () => Preview(copy));
        }

        // BeginDisplayPreview commits other pending settings. This trial must not save anything.
        static Action Preview(PcSettingsData copy)
        {
            if (!PcSettingsRuntime.IsDesktopPlayer) return null;
            int width = Screen.width, height = Screen.height;
            var mode = Screen.fullScreenMode;
            var refresh = Screen.currentResolution.refreshRateRatio;
            string tier = Game.Rendering.QualityTiers.Current;
            int sync = QualitySettings.vSyncCount, fps = Application.targetFrameRate;
            void Undo()
            {
                Screen.SetResolution(width, height, mode, refresh);
                Game.Rendering.QualityTiers.Apply(tier, persist: false);
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = fps;
            }
            try
            {
                PcSettingsRuntime.ApplyDisplay(copy.display);
                string requested = TierChoices.ToQualityLevel(copy.graphicsTier) ?? PcSettingsRuntime.AutoTier();
                if (!Game.Rendering.QualityTiers.Apply(requested, persist: false)) { Undo(); return null; }
                PcSettingsRuntime.ApplyFramePacing(copy);
                return Undo;
            }
            catch
            {
                Undo();
                throw;
            }
        }

        public static CourseModel Graphics(PcSettingsData pending, string monitor, Func<Action> preview)
        {
            var m = new CourseModel("grafika", "monitor jakosc fps", "testuj", "przywroc-po-czasie",
                monitor, pending?.graphicsTier, pending == null ? null : pending.vsync ? "VSync" :
                pending.fpsCap == 0 ? "Bez limitu" : pending.fpsCap.ToString());
            if (pending?.display == null || preview == null) return m;
            m.Ready = true;
            m.Notice = pending.display.UsesNativeResolution ? "Rozdzielczość natywna" :
                $"{pending.display.width} × {pending.display.height}";
            m.run = () => (m.restore = preview()) != null;
            return m;
        }

        public void Press(bool secondary)
        {
            if (!(secondary ? SecondaryReady : Ready)) return;
            if (View == "zapis" && !secondary && alternative != null)
            {
                Ready = false;
                SecondaryReady = true;
                Notice = "Zastąpić poprzedni zapis?";
                return;
            }
            if (secondary && timer.Pending) { Restore(); return; }
            if (!(secondary ? alternative : run)()) { Notice = "Operacja nie powiodła się"; return; }
            Ready = false;
            SecondaryReady = View == "grafika";
            if (SecondaryReady) { timer.Start(); Countdown(); }
            else Notice = View == "zapis" ? "Zapisano kurs" : "Gotowe";
        }

        void Countdown() => Notice = $"Przywrócenie obrazu za {timer.SecondsLeft} s";

        public bool Tick(float elapsed)
        {
            if (!timer.Pending) return false;
            int before = timer.SecondsLeft;
            if (timer.Tick(elapsed)) Restore();
            else if (before != timer.SecondsLeft) Countdown();
            else return false;
            return true;
        }

        public void Restore()
        {
            if (restore == null) return;
            var revert = restore;
            restore = null;
            timer.Revert();
            revert();
            SecondaryReady = false;
            Ready = true;
            Notice = "Przywrócono tryb ekranu";
        }
    }
}
