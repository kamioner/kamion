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

        static void Feed(object device, float x, float y)
        {
            // Set the synthetic stick synchronously even when the runner is between input updates.
            var stick = device.GetType().GetProperty("stick").GetValue(device);
            InputType("LowLevel.InputState").GetMethods()
                .Single(m => m.Name == "Change" && m.IsGenericMethod && !m.GetParameters()[1].ParameterType.IsByRef)
                .MakeGenericMethod(typeof(Vector2))
                .Invoke(null, new object[] { stick, new Vector2(x, y), null, null });
        }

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
                typeof(ControlSettingsPanel).GetField("m_Preview", Private).SetValue(panel, new PedalPreview(settings, profiles));
                var refresh = typeof(ControlSettingsPanel).GetMethod("RefreshPedals", Private);
                string Value(string name) => panel.GetComponentsInChildren<Text>(true).Single(t => t.name == "Pedal" + name).text;
                void Check(string raw, string expected)
                {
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
                Feed(device, 0, 0); Check("0,0", "0%/100%/100%");
                Feed(device, .5f, .5f); Check(".5,.5", "40%/50%/50%");
                Feed(device, 1, 1); Check("1,1", "100%/0%/0%");
                Feed(device, .2f, 1); Check(".2,1", "0%/0%/80%");
                Feed(device, .95f, 0); Check(".95,0", "100%/100%/5%");
                Disconnect(device);
                device = null;
                Check("disconnect", "—/—/—");
                device = Connect();
                Feed(device, 0, 1); Check("reconnect 0,1", "0%/0%/100%");
                profile.clutch.control = "";
                Disconnect(device);
                device = Connect();
                Feed(device, 1, .5f); Check("missing clutch", "100%/50%/—");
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
