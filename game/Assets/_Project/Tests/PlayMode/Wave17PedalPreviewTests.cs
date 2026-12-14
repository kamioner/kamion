namespace Game.Tests
{
    using System;
    using System.Linq;
    using System.Reflection;
    using Game.Controls;
    using Game.UI;
    using Game.Vehicle.Runtime;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.UI;

    public sealed class Wave17PedalPreviewTests
    {
        // PlayMode has no direct reference to Unity.InputSystem. WORKING_VALUE synthetic joystick.
        static Type InputType(string name) =>
            Type.GetType("UnityEngine.InputSystem." + name + ", Unity.InputSystem", true);
        static readonly Type Api = InputType("InputSystem");
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        const string Product = "B342 synthetic pedals";

        static object Connect()
        {
            var type = InputType("Layouts.InputDeviceDescription");
            var description = Activator.CreateInstance(type);
            type.GetProperty("deviceClass").SetValue(description, "Joystick");
            type.GetProperty("product").SetValue(description, Product);
            return Api.GetMethod("AddDevice", new[] { type }).Invoke(null, new[] { description });
        }

        static void Disconnect(object device) =>
            Api.GetMethod("RemoveDevice", new[] { InputType("InputDevice") }).Invoke(null, new[] { device });

        static WheelAxisBinding Axis(string path, AxisCalibration cal) =>
            new WheelAxisBinding { control = path, calibrated = true, calibration = cal };

        [Test]
        public void MenuReadsCalibratedPedalsWithoutDrivingOrSaving()
        {
            var wheelPrefs = PlayerPrefs.GetString(WheelSettings.PrefKey);
            var controlPrefs = PlayerPrefs.GetString(ControlSettings.PrefKey);
            var profile = new WheelDeviceProfile { id = "test17", productContains = Product,
                steer = Axis("stick/x", AxisCalibration.Steering(-1, 0, 1)),
                throttle = Axis("stick/x", AxisCalibration.Pedal(-1, 1)),
                brake = Axis("stick/y", AxisCalibration.Pedal(0, 1)),
                clutch = Axis("stick/x", AxisCalibration.Pedal(1, 0)) };
            profile.brake.calibration.invert = true;
            var settings = new WheelSettings();
            settings.SetCalibration(new WheelCalibrationRecord { profileId = profile.id,
                hasThrottle = true, throttle = AxisCalibration.Pedal(0, 1, .2f, .05f) });
            var profiles = new WheelProfileSet { profiles = new[] { profile } };
            var vehicle = new GameObject("B342").AddComponent<VehicleBody>();
            var initial = vehicle.Input;
            int edits = 0;
            var panel = ControlSettingsPanel.Create(null, ControlSettings.Defaults(), () => edits++, null);
            object device = null;
            try
            {
                panel.OverrideScreen(new Vector2(1920, 1080), new Rect(0, 0, 1920, 1080), 96, true);
                // Keep Input System binding and hotplug real. Supply WORKING_VALUE raw readings at the HID boundary.
                float x = 0, y = 0;
                Func<object, float> sample = axis =>
                {
                    var name = (string)axis.GetType().GetProperty("name").GetValue(axis);
                    return name == "x" ? x : name == "y" ? y : throw new InvalidOperationException(name);
                };
                var preview = typeof(PedalPreview).GetConstructors(Private).Single()
                    .Invoke(new object[] { settings, profiles, sample });
                typeof(ControlSettingsPanel).GetField("m_Preview", Private).SetValue(panel, preview);
                var refresh = typeof(ControlSettingsPanel).GetMethod("RefreshPedals", Private);
                string Value(string name) => panel.GetComponentsInChildren<Text>(true).Single(t => t.name == "Pedal" + name).text;
                void Check(float rawX, float rawY, string raw, string expected)
                {
                    x = rawX;
                    y = rawY;
                    refresh.Invoke(panel, null);
                    string actual = Value("Gaz") + "/" + Value("Hamulec") + "/" + Value("Sprzęgło");
                    TestContext.WriteLine($"WORKING_VALUE {raw} expected={expected} UI={actual} inputChanged={!initial.Equals(vehicle.Input)} edits={edits}");
                    Assert.AreEqual(expected, actual);
                    Assert.AreEqual(initial, vehicle.Input);
                    Assert.AreEqual(0, edits);
                    Assert.AreEqual(wheelPrefs, PlayerPrefs.GetString(WheelSettings.PrefKey));
                    Assert.AreEqual(controlPrefs, PlayerPrefs.GetString(ControlSettings.PrefKey));
                }

                device = Connect();
                Check(0, 0, "0,0", "0%/100%/100%");
                Check(.5f, .5f, ".5,.5", "40%/50%/50%");
                Check(1, 1, "1,1", "100%/0%/0%");
                Check(.2f, 1, ".2,1", "0%/0%/80%");
                Check(.95f, 0, ".95,0", "100%/100%/5%");
                Disconnect(device);
                device = null;
                Check(0, 0, "disconnect", "—/—/—");
                device = Connect();
                Check(0, 1, "reconnect 0,1", "0%/0%/100%");
                profile.clutch.control = "";
                Disconnect(device);
                device = Connect();
                Check(1, .5f, "missing clutch", "100%/50%/—");
            }
            finally
            {
                if (device != null) Disconnect(device);
                UnityEngine.Object.DestroyImmediate(panel.gameObject);
                UnityEngine.Object.DestroyImmediate(vehicle.gameObject);
            }
        }
    }
}
