using System;
using Game.Cameras;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.UI.Driving;
using Game.UI.Navigation;
using UnityEngine;

namespace Game.UI.Skins.M08
{
    // One instance per driver. Sample on the HUD tick before refreshing the open page.
    public sealed class Model
    {
        public readonly string[] Cab = new string[4], Alerts = new string[5],
            Route = new string[5], Views = new string[4];
        public Action SwitchView, Resolve, OpenMap, CycleCamera, Profile;
        public bool HasVehicle { get; private set; }
        public string CameraName { get; private set; }

        static readonly string[] Turns = { "Prosto", "Lekko w prawo", "W prawo", "Ostro w prawo",
            "Lekko w lewo", "W lewo", "Ostro w lewo", "Zawróć", "Rondo", "Cel" };

        sealed class Reading
        {
            int last;
            string text;
            public string Get(int value, string unit = null)
            {
                if (text == null || last != value)
                {
                    last = value;
                    text = unit == null ? $"{value / 60:00}:{value % 60:00}" : value + unit;
                }
                return text;
            }
        }

        readonly Reading clock = new(), duration = new(), distance = new(), eta = new();
        static readonly string[] Speeds = BuildSpeeds();
        static string[] BuildSpeeds()
        {
            var values = new string[256];
            for (int i = 0; i < values.Length; i++) values[i] = HudTexts.Speed(i) + " km/h";
            return values;
        }

        public void Sample(CabScreens screens, NavigationService nav, MiniMapView map,
            CameraRig rig, MirrorGlassImage left, MirrorGlassImage right,
            in HudWarningInput warnings, bool? reverseActive = null)
        {
            ReadVehicle(screens ? screens.State : (CabDisplayState?)null, warnings);
            ReadRoute(nav, map, screens ? screens.State.ClockMinutes : (int?)null);
            OpenMap = map ? map.OnOpenMap : null;
            if (camera != rig || !rig)
            {
                camera = rig;
                CycleCamera = rig ? rig.NextMode : null;
            }
            CameraName = !rig ? null : rig.mode == CameraMode.Cab ? "Kabina" :
                rig.mode == CameraMode.Chase ? "Zza pojazdu" : "Orbita";
            Views[0] = rig ? Active(rig.mode == CameraMode.Cab) : null;
            Views[1] = rig ? Active(rig.mode == CameraMode.Chase) : null;
            Views[2] = reverseActive.HasValue ? Active(reverseActive.Value) : null;
            bool l = left && left.isActiveAndEnabled && left.texture;
            bool r = right && right.isActiveAndEnabled && right.texture;
            Views[3] = l && r ? "Oba" : l ? "Lewe" : r ? "Prawe" : left || right ? "Wyłączone" : null;
        }

        CameraRig camera;
        static string Active(bool on) => on ? "Aktywna" : "Nieaktywna";

        public void ReadVehicle(CabDisplayState? state, in HudWarningInput w)
        {
            HasVehicle = state.HasValue;
            var s = state.GetValueOrDefault();
            Cab[0] = HasVehicle ? Speeds[Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(s.SpeedKmh)), 0, Speeds.Length - 1)] : null;
            Cab[1] = HasVehicle ? duration.Get(s.DrivingMinutes) : null;
            Cab[2] = HasVehicle ? clock.Get(s.ClockMinutes) : null;
            Alerts[0] = w.AbsFault || s.AbsFault ? HudTexts.Warning(HudWarning.AbsFault) :
                w.TrailerAbsFault || s.TrailerAbsFault ? HudTexts.Warning(HudWarning.TrailerAbsFault) :
                w.AbsActive || s.AbsActive ? HudTexts.Warning(HudWarning.AbsActive) : null;
            Alerts[1] = w.TrailerEmergency ? HudTexts.Warning(HudWarning.TrailerEmergency) :
                w.ParkDriveAway || s.ParkingBrakeWarning ? HudTexts.Warning(HudWarning.ParkDriveAway) :
                w.ParkingBrake || s.ParkingBrake ? HudTexts.Warning(HudWarning.ParkingBrake) : null;
            Alerts[2] = w.AirLow || s.AirLowWarning ? HudTexts.Warning(HudWarning.AirLow) : null;
            Alerts[3] = s.ShiftMessage;
            Alerts[4] = w.RoadLimitHeightCm > 0 ? HudTexts.Warning(HudWarning.RoadLimitHeight, w) : null;
        }

        void ReadRoute(NavigationService nav, MiniMapView map, int? minutes)
        {
            Array.Clear(Route, 0, Route.Length);
            if (nav && nav.WithoutGps) { Cab[3] = "Z pamięci"; return; }
            Cab[3] = nav && nav.Ready ? "Bez trasy" : null;
            if (!nav || !nav.Ready || !nav.Guidance.HasRoute || nav.Path == null) return;
            var g = nav.Guidance;
            if (nav.ShowTurn && g.Arrived) Route[0] = "Cel osiągnięty";
            else if (nav.ShowTurn && g.OnRoute && g.Next >= 0 && g.Next < nav.Path.ManCount)
            {
                Route[0] = Turns[(int)nav.Path.ManType[g.Next]];
                Route[1] = distance.Get(Mathf.RoundToInt(g.NextM), " m");
            }
            Route[2] = map ? map.ActiveVillage(nav.Path, g, true) : null;
            if (minutes.HasValue && g.OnRoute)
                Route[3] = eta.Get((minutes.Value + Mathf.CeilToInt(g.RemainingSeconds / 60f)) % 1440);
            Route[4] = g.NeedsReroute ? "Przeliczanie" : g.OnRoute ? "Na trasie" : "Poza trasą";
            Cab[3] = Route[0] ?? Route[4];
        }
    }
}
