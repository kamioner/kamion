using Game.Controls;
using Xunit;

namespace ControlsRunner.Tests
{
    /// <summary>
    /// ZC-25 (artifacts/grok-zc-25-s25/USTALENIA.tsv, wiersz P1): the combinedAxis/Shared flag enables the shared
    /// throttle/brake axis, but WheelCalibrationRecord never stored its calibration and Bind applied the profile's
    /// -1..1 centre-0 guess even when the shared axis falls back to the plain throttle control (all shipped profiles
    /// have an empty combined.control) — gas at rest or a brake that can never engage. These tests pin the fix:
    /// the wizard stores the shared-axis calibration (hasCombined/combined) and Bind/Sample only SplitCombined with
    /// it; until then the axis is read with plain pedal semantics (AutoPedal, brake 0).
    /// Note: the offline JsonUtility shim is flat-only, so JSON round-trips of nested records are covered by the
    /// Unity EditMode suite (WheelLabTests), not here — UNVERIFIED offline.
    /// </summary>
    public class WheelCombinedAxisZC25Tests
    {
        // Built in code: the offline JsonUtility shim parses flat fields only, nested profiles would be ignored.
        static WheelProfileSet Profiles(string combinedControl, bool combinedCalibrated)
        {
            var set = new WheelProfileSet();
            set.profiles = new[]
            {
                new WheelDeviceProfile
                {
                    id = "fixture",
                    throttle = new WheelAxisBinding { control = "z", calibration = new AxisCalibration { rawMin = 1f, rawMax = 0f, rawCentre = 1f } },
                    combined = new WheelAxisBinding
                    {
                        control = combinedControl,
                        calibrated = combinedCalibrated,
                        calibration = new AxisCalibration { rawMin = -1f, rawMax = 1f, rawCentre = 0f }
                    }
                }
            };
            set.Sanitize();
            return set;
        }

        [Fact]
        public void StoredCombinedCalibration_WinsOverProfileGuess()
        {
            var set = Profiles("", false);   // no combined control in the profile: fallback to the throttle axis
            var p = set.ById("fixture");
            var rec = new WheelCalibrationRecord
            {
                profileId = "fixture",
                hasCombined = true,
                combined = AxisCalibration.Steering(-1f, 0.1f, 1f)   // rest = 0.1, both ends measured
            };
            var cal = WheelSettings.CombinedCalibration(p, rec, combinedControlPresent: false, out bool calibrated);
            Assert.True(calibrated);
            Assert.Same(rec.combined, cal);
            // Rest reads as both pedals released; the ends are throttle/brake.
            WheelAxisMath.SplitCombined(0.1f, cal, out float t, out float b);
            Assert.Equal(0f, t); Assert.Equal(0f, b);
            WheelAxisMath.SplitCombined(1f, cal, out t, out b);
            Assert.Equal(1f, t, 3); Assert.Equal(0f, b);
            WheelAxisMath.SplitCombined(-1f, cal, out t, out b);
            Assert.Equal(0f, t); Assert.Equal(1f, b, 3);
        }

        [Fact]
        public void ThrottleAxisFallback_IsNotCalibrated_UntilWizardStoresCombined()
        {
            var set = Profiles("", false);
            var p = set.ById("fixture");
            // No stored record (old save): the -1..1 centre-0 guess must NOT be treated as calibration.
            var cal = WheelSettings.CombinedCalibration(p, null, combinedControlPresent: false, out bool calibrated);
            Assert.False(calibrated);
            // Same when a record exists but hasCombined is false.
            var rec = new WheelCalibrationRecord { profileId = "fixture", hasThrottle = true };
            WheelSettings.CombinedCalibration(p, rec, false, out calibrated);
            Assert.False(calibrated);
            // The bug this guards against: SplitCombined of the throttle rest (raw=1 for this fixture) with the
            // profile guess would read full throttle with the foot off.
            WheelAxisMath.SplitCombined(1f, cal, out float t, out _);
            Assert.Equal(1f, t);   // what the old code did — gas at rest
            // The fixed path uses AutoPedal instead: first reading = rest = 0, full press = 1, brake stays 0.
            var auto = AutoPedal.Create(1f);
            Assert.Equal(0f, auto.Value(1f, 0f, 0f));   // rest
            Assert.Equal(1f, auto.Value(0f, 0f, 0f), 3); // full press on a 1..0 axis
        }

        [Fact]
        public void ProfileCombinedControl_RespectsCalibratedFlag()
        {
            var calibratedSet = Profiles("z", true);
            var cal = WheelSettings.CombinedCalibration(calibratedSet.ById("fixture"), null, true, out bool calibrated);
            Assert.True(calibrated);
            Assert.Equal(-1f, cal.rawMin);

            var guessSet = Profiles("z", false);
            WheelSettings.CombinedCalibration(guessSet.ById("fixture"), null, true, out calibrated);
            Assert.False(calibrated);
        }

        [Fact]
        public void Record_Sanitize_KeepsCombinedFieldSafe()
        {
            var rec = new WheelCalibrationRecord { profileId = "x", combined = null };
            rec.Sanitize();
            Assert.NotNull(rec.combined);
            Assert.False(rec.hasCombined);

            var settings = WheelSettings.Defaults();
            settings.SetCalibration(new WheelCalibrationRecord
            {
                profileId = "fixture", hasCombined = true, combined = AxisCalibration.Steering(-1f, 0f, 1f)
            });
            var loaded = settings.CalibrationFor("fixture");
            Assert.True(loaded.hasCombined);
            Assert.Equal(0f, loaded.combined.rawCentre);
        }
    }
}
