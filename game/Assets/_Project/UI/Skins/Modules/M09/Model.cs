using System;
using Game.Controls;
using Game.UI.CabDisplays;
using UnityEngine;

namespace Game.UI.Skins.M09
{
    public enum Page { Phone, Traffic, Rest, Training }

    // Owned by the host. Gameplay references UI, so Gameplay supplies snapshots and commands.
    public sealed class Model
    {
        public readonly TouchSteeringWheel Wheel;
        public readonly TouchControls Pedals;
        public string Steering { get; private set; }
        public string Pressure { get; private set; }
        public string Gear { get; private set; }
        public string Queue, Jam, Detour, Place, Duration, Clutch, Reverse;
        public Action Wait, Reroute, Rest, Resume, Repeat;
        public string Focus;
        int angle = int.MinValue, gas = -1, brake = -1, gear = int.MinValue;

        public Model(TouchSteeringWheel wheel = null, TouchControls pedals = null)
        {
            Wheel = wheel;
            Pedals = pedals;
        }

        public bool Ready => Wheel != null && Pedals != null && Wheel.Enabled && Pedals.Enabled;

        // Call after sampling the same driver inputs as TouchWidgets.
        public void Sample(in CabDisplayState state)
        {
            if (!Ready) return;
            int a = Mathf.RoundToInt(Wheel.WheelDeg);
            int g = Mathf.RoundToInt(Pedals.ThrottleRaw * 100);
            int b = Mathf.RoundToInt(Pedals.BrakeRaw * 100);
            if (angle != a) Steering = $"{angle = a}°";
            if (gas != g || brake != b) Pressure = $"Gaz {gas = g}%   Hamulec {brake = b}%";
            if (gear != state.Gear)
            {
                gear = state.Gear;
                Gear = gear == 0 ? "N" : gear < 0 ? "R" : gear.ToString();
            }
        }

        // Host passes FollowingController.Count and the local BayQueue / routing status.
        public void Traffic(int count, string jam, string detour, Action wait, Action reroute)
        {
            Queue = count.ToString();
            Jam = jam;
            Detour = detour;
            Wait = wait;
            Reroute = reroute;
        }

        // Host verifies the entire combination is parked before supplying the rest command.
        public void Stop(string place, TimeSpan duration, Action rest, Action resume)
        {
            Place = place;
            Duration = string.IsNullOrEmpty(place) ? null : duration.ToString("c");
            Rest = rest;
            Resume = resume;
        }

        // ClutchExercise.Trial.Total.ToString() and ReverseTrace.Attempt.Result.
        public void Training(string clutch, string reverse, Action repeat)
        {
            Clutch = clutch;
            Reverse = reverse;
            Repeat = repeat;
        }

        internal string Read(Page page, int i) => page switch
        {
            Page.Phone => !Ready ? null : i == 0 ? Steering : i == 1 ? Pressure : Gear,
            Page.Traffic => i == 0 ? Queue : i == 1 ? Jam : Detour,
            Page.Rest => i == 0 ? Place : Duration,
            Page.Training => i == 0 ? Clutch : Reverse,
            _ => null
        };

        internal Action Command(Page page, int i) => page switch
        {
            Page.Traffic => i == 0 ? Wait : string.IsNullOrEmpty(Detour) ? null : Reroute,
            Page.Rest => string.IsNullOrEmpty(Place) ? null : i == 0 ? Rest : Resume,
            Page.Training => Repeat,
            _ => null
        };
    }
}

