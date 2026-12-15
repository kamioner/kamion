using System;
using Game.Cameras;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using Game.Vehicle.Physics;
using UnityEngine;

namespace Game.UI.Skins.M07
{
    public enum DriverPage { Mail, Radio, Photos, Extended }

    // One instance per open page. Actions belong to the host and survive tree replacement.
    public sealed class DriverModel
    {
        public readonly DriverPage Page;
        internal readonly string[] Values;
        public Action Primary, Secondary;
        public bool Muted, HudHidden;

        public DriverModel(DriverPage page)
        {
            Page = page;
            Values = new string[DriverContract.Fields[(int)page].Length];
        }

        public void Mail(NavigationService navigation, string tripId, string sender)
        {
            Check(DriverPage.Mail);
            int i = navigation && !string.IsNullOrEmpty(tripId) ? Array.IndexOf(navigation.TripIds, tripId) : -1;
            Values[0] = sender;
            Values[1] = i >= 0 && i < navigation.TripLabels.Length ? navigation.TripLabels[i] : null;
        }

        public void Radio(string level, bool muted, string station = CabDisplayText.RadioBand + " " + CabDisplayText.RadioFreq)
        {
            Check(DriverPage.Radio);
            Muted = muted;
            Values[0] = station;
            Values[1] = muted ? "Wyciszono" : level;
        }

        public void Photos(CameraRig rig, string album, bool hidden)
        {
            Check(DriverPage.Photos);
            HudHidden = hidden;
            Values[0] = !rig ? null : rig.mode switch
            {
                CameraMode.Cab => "Kabina",
                CameraMode.Chase => "Za pojazdem",
                CameraMode.Orbit => "Swobodna",
                _ => null
            };
            Values[1] = album;
        }

        int litres = -1, minutes = -1, axes = -1;
        bool work;
        public void Drive(in CabDisplayState cab, WheelGroup wheels, int? workMinutes = null)
        {
            Check(DriverPage.Extended);
            Values[0] = HudTexts.RpmHundreds(Mathf.RoundToInt(cab.EngineRpm / 100f));
            Values[1] = HudTexts.Cruise(Mathf.RoundToInt(cab.BrakeCruiseKmh));
            Values[2] = HudTexts.RetarderStages[Mathf.Clamp(cab.RetarderLever, 0, HudTexts.RetarderStages.Length - 1)];
            int fuel = Mathf.RoundToInt(cab.FuelLitres);
            if (litres != fuel) Values[3] = (litres = fuel) + " l";
            int time = workMinutes ?? cab.DrivingMinutes;
            if (minutes != time || work != workMinutes.HasValue)
            {
                minutes = time;
                work = workMinutes.HasValue;
                Values[4] = (work ? "Praca " : "Jazda ") + time / 60 + ":" + (time % 60).ToString("00");
            }
            int count = wheels?.Axles.Length ?? 0;
            if (axes != count)
            {
                axes = count;
                Values[5] = count > 0 ? count.ToString() : null;
            }
        }

        void Check(DriverPage page)
        {
            if (Page != page) throw new InvalidOperationException();
        }
    }

    internal static class DriverContract
    {
        internal static readonly string[] Paths = { "poczta", "radio", "zdjecia", "rozszerzony" };
        internal static readonly string[][] Fields = {
            new[] { "nadawca", "oferta" }, new[] { "stacja", "poziom" },
            new[] { "kamera", "album" },
            new[] { "obroty", "tempomat", "retarder", "paliwo", "czas-pracy", "osie" }
        };
        internal static readonly string[][] Actions = {
            new[] { "czytaj", "przejdz" }, new[] { "wybierz", "wycisz" },
            new[] { "ukryj-hud", "zapisz" }, new[] { "zwin", "panel" }
        };
    }
}
