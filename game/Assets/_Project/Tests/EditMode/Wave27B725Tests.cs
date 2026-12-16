using Game.Controls;
using NUnit.Framework;
using static Game.Controls.Wave27DeviceMatch;

namespace Game.Tests
{
    // WORKING_VALUE: all identifiers, paths and device descriptions are synthetic.
    public class Wave27B725Tests
    {
        static WheelDeviceProfile Profile(string id, int pid) => new WheelDeviceProfile
        {
            id = id, vendorId = 7, productIds = new[] { pid }, productContains = id,
            steer = new WheelAxisBinding { control = id + "/x" },
            throttle = new WheelAxisBinding { control = id + "/y" },
            buttons = new[] { new WheelButtonBinding { control = id + "/key", action = "ShiftUp" } }
        };

        readonly WheelProfileSet profiles = new WheelProfileSet
        {
            profiles = new[] { Profile("alpha", 1), Profile("beta", 2) }
        };
        readonly WheelSettings settings = new WheelSettings
        {
            calibrations = new[] {
                new WheelCalibrationRecord { profileId = "beta", hasThrottle = true },
                new WheelCalibrationRecord { profileId = "alpha", hasSteer = true }
            }
        };

        void Check(Result result, int liveId, string id)
        {
            Assert.AreEqual(liveId, result.Source.RuntimeId);
            Assert.AreEqual(State.Matched, result.Status);
            Assert.AreSame(profiles.ById(id), result.Profile);
            Assert.AreSame(settings.CalibrationFor(id), result.Calibration);
            Assert.AreEqual(id + "/x", result.Profile.steer.control);
            Assert.AreEqual(id + "/y", result.Profile.throttle.control);
            Assert.AreEqual(id + "/key", result.Profile.buttons[0].control);
            Assert.AreEqual(WheelAction.ShiftUp, result.Profile.buttons[0].Parse());
        }

        [Test]
        public void ReverseDisconnectAndReconnectWithReusedId()
        {
            var a = new Device(11, 7, 1, null);
            var b = new Device(12, 7, 2, null);
            var first = Resolve(new[] { a, b }, profiles, settings);
            Check(first[0], 11, "alpha");
            Check(first[1], 12, "beta");
            var reversed = Resolve(new[] { b, a }, profiles, settings);
            Check(reversed[0], 12, "beta");
            Check(reversed[1], 11, "alpha");
            Check(Resolve(new[] { b }, profiles, settings)[0], 12, "beta");
            Assert.IsEmpty(Resolve(new Device[0], profiles, settings));
            var again = Resolve(new[] { new Device(11, 7, 2, null), new Device(13, 7, 1, null) }, profiles, settings);
            Check(again[0], 11, "beta");
            Check(again[1], 13, "alpha");
        }

        [Test]
        public void TwinsRequireChoiceAndLeaveSavedBindingsIntact()
        {
            var a = new Device(21, 7, 1, "alpha");
            var twin = new Device(22, 7, 1, "alpha");
            Assert.AreSame(profiles.Find(7, 1, a.Product), profiles.Find(7, 1, twin.Product));
            var before = UnityEngine.JsonUtility.ToJson(profiles) + settings.ToJson();
            var results = Resolve(new[] { twin, new Device(23, 7, 2, null), a }, profiles, settings);
            foreach (var r in new[] { results[0], results[2] })
            {
                Assert.AreEqual(State.NeedsChoice, r.Status);
                Assert.IsNull(r.Profile);
                Assert.IsNull(r.Calibration);
            }
            Check(results[1], 23, "beta");
            Assert.AreEqual(before, UnityEngine.JsonUtility.ToJson(profiles) + settings.ToJson());
        }

        [Test]
        public void NameFallbackRespectsKnownVendor()
        {
            var results = Resolve(new[] { new Device(31, 0, 0, "USB ALPHA"), new Device(32, 8, 0, "alpha") },
                profiles, settings);
            Check(results[0], 31, "alpha");
            Assert.AreEqual(State.Unmatched, results[1].Status);
            Assert.IsNull(results[1].Profile);
            Assert.IsNull(results[1].Calibration);
        }
    }
}
