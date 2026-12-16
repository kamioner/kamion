using Game.Controls;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public class B939Tests
    {
        // WORKING_VALUE: synthetic devices and tuning. Never write the player's preferences.
        [TestCase("A", "B")]
        [TestCase("B", "A")]
        public void ResetOnlyCurrentForcesSurvivesReload(string current, string other)
        {
            var profiles = new WheelProfileSet { profiles = new[] { Device("A"), Device("B") } };
            string devices = JsonUtility.ToJson(profiles);
            var active = Copy(current);
            var second = Copy(other);
            string before = active.ToJson();
            string untouched = second.ToJson();
            Debug.Log($"B939 input {before} other {untouched} devices {devices}");

            var expected = WheelSettings.FromJson(before);
            var defaults = WheelSettings.Defaults();
            expected.enableDeviceForce = defaults.enableDeviceForce;
            expected.forceFeedbackEnabled = defaults.forceFeedbackEnabled;
            expected.forceFeedback = defaults.forceFeedback;

            active.ResetForceFeedback();
            var restarted = WheelSettings.FromJson(active.ToJson());
            Debug.Log($"B939 output {restarted.ToJson()}");
            Assert.AreEqual(expected.ToJson(), restarted.ToJson());
            restarted.ResetForceFeedback();
            Assert.AreEqual(expected.ToJson(), restarted.ToJson(), "Second reset changed the saved settings");
            Assert.AreEqual(untouched, WheelSettings.FromJson(second.ToJson()).ToJson());
            Assert.AreEqual(devices, JsonUtility.ToJson(profiles));
        }

        static WheelDeviceProfile Device(string id) => new WheelDeviceProfile
        {
            id = id, forceFeedback = true,
            steer = new WheelAxisBinding { control = "axis" + id },
            buttons = new[] { new WheelButtonBinding { action = "Horn", control = "button" + id } }
        };

        static WheelSettings Copy(string id)
        {
            var s = WheelSettings.Defaults();
            s.profileOverride = id;
            s.centreDead = id == "A" ? .1f : .2f;
            s.progressive = true;
            s.rangeDeg = id == "A" ? 600f : 720f;
            s.SetCalibration(new WheelCalibrationRecord { profileId = id, hasSteer = true, deviceRangeDeg = s.rangeDeg });
            s.enableDeviceForce = true;
            s.forceFeedbackEnabled = false;
            s.forceFeedback.gain = id == "A" ? .5f : .75f;
            s.forceFeedback.maxOutput = .4f;
            return WheelSettings.FromJson(s.ToJson());
        }
    }
}
