using System;
using System.Globalization;
using Game.UI.Navigation;

namespace Game.UI.Skins.M13
{
    // One snapshot per operation. The host owns the transaction and vehicle state.
    public sealed class M13Model
    {
        public readonly string Page;
        internal readonly string[] Values;
        internal readonly Action[] Commands;
        readonly Func<bool> stopped;
        readonly bool complete;
        public bool Passive => Page == "mandat" || Page == "powiadomienie";

        M13Model(string page, string[] values, Action[] commands, bool complete = true, Func<bool> stopped = null)
        {
            Page = page;
            Values = values;
            Commands = commands;
            this.complete = complete;
            this.stopped = stopped;
        }

        static bool Present(string value) => !string.IsNullOrWhiteSpace(value);

        public static M13Model Pause(NavigationService nav, Action resume, Action options, Action save)
        {
            string course = nav ? nav.Trip?.Label : null;
            return new M13Model("pauza", new[] { Present(course) ? course : "Brak aktywnego kursu" },
                new[] { resume, options, save });
        }

        public static M13Model Fine(string reason, decimal? amount, Func<bool> stopped, Action inspect)
        {
            bool valid = amount >= 0;
            return new M13Model("mandat", new[] { Present(reason) ? reason : "Brak przyczyny",
                valid ? amount.Value.ToString("F2", CultureInfo.GetCultureInfo("pl-PL")) + " PLN" : "Brak kwoty" },
                new[] { inspect }, valid && Present(reason), stopped);
        }

        public static M13Model DisplayChange(Game.UI.Settings.PcSettingsPanel settings, string choice) =>
            Dialog("Po anulowaniu wrócą poprzednie ustawienia obrazu.", choice,
                settings.RevertDisplay, settings.KeepDisplay);

        public static M13Model Dialog(string consequence, string choice, Action cancel, Action confirm) =>
            new M13Model("dialog", new[] { Present(consequence) ? consequence : "Brak opisu skutków",
                Present(choice) ? choice : "Brak wyboru" }, new[] { cancel, confirm },
                Present(choice) && Present(consequence));

        public static M13Model TripNotice(NavigationService nav, Func<bool> stopped, Action open) =>
            Notice(nav ? nav.TripNotice : null, stopped, open);

        public static M13Model Notice(string result, Func<bool> stopped, Action open) =>
            new M13Model("powiadomienie", new[] { Present(result) ? result : "Brak wyniku operacji" },
                new[] { open }, Present(result), stopped);

        internal bool CanRun(int index) => Commands[index] != null &&
            (complete || (Page == "dialog" && index == 0)) && (!Passive || stopped?.Invoke() == true);
    }
}
