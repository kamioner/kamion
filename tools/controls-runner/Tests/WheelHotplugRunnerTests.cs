using Game.Controls;
using Xunit;

namespace ControlsRunner.Tests
{
    /// <summary>
    /// Offline check of the PC-wheel bind policy (no Unity, no HID). The live HidWheelDriverInput path
    /// uses the same WheelBindPolicy / ButtonEdges rules.
    /// </summary>
    public class WheelHotplugRunnerTests
    {
        [Fact]
        public void UnrelatedDevice_DoesNotDirtyALiveWheel()
        {
            Assert.False(WheelBindPolicy.MarksDirty(haveDevice: true, changeIsCurrentDevice: false, changeIsJoystick: false));
            Assert.True(WheelBindPolicy.MarksDirty(haveDevice: true, changeIsCurrentDevice: true, changeIsJoystick: true));
            Assert.True(WheelBindPolicy.MarksDirty(haveDevice: false, changeIsCurrentDevice: false, changeIsJoystick: true));
            Assert.False(WheelBindPolicy.MarksDirty(haveDevice: false, changeIsCurrentDevice: false, changeIsJoystick: false));
        }

        [Fact]
        public void LiveWheel_IsKept_LostWheel_IsRescanned()
        {
            Assert.True(WheelBindPolicy.KeepCurrent(connected: true, steerResolved: true));
            Assert.False(WheelBindPolicy.KeepCurrent(connected: false, steerResolved: true));
            Assert.False(WheelBindPolicy.KeepCurrent(connected: true, steerResolved: false));
        }

        [Fact]
        public void SameDeviceRebind_KeepsUncalibratedCentre()
        {
            Assert.True(WheelBindPolicy.ReuseAutoAxes(sameDevice: true, sameProfile: true, hasCentre: true));
            Assert.False(WheelBindPolicy.ReuseAutoAxes(sameDevice: true, sameProfile: true, hasCentre: false));
            Assert.False(WheelBindPolicy.ReuseAutoAxes(sameDevice: false, sameProfile: true, hasCentre: true));
            Assert.False(WheelBindPolicy.ReuseAutoAxes(sameDevice: true, sameProfile: false, hasCentre: true));
        }

        [Fact]
        public void AutoSteer_CentreSurvivesWhenNotRecreated()
        {
            var a = AutoSteer.Create(1f);
            Assert.Equal(0f, a.Value(0.5f, false, 0f));
            Assert.Equal(1f, a.Value(1f, false, 0f));
            // A rebind that reused this instance must still treat 0.5 as centre, not the turned reading.
            Assert.Equal(0f, a.Value(0.5f, false, 0f));
            var reset = AutoSteer.Create(1f);
            Assert.Equal(0f, reset.Value(1f, false, 0f));   // a fresh instance takes the turned reading as centre
        }

        [Fact]
        public void HeldButtonAtBind_IsNotARisingEdge()
        {
            var e = new ButtonEdges(2);
            e.Pressed(0, true);   // bind primes by reading the held level
            Assert.False(e.Pressed(0, true));
            Assert.False(e.Pressed(0, false));
            Assert.True(e.Pressed(0, true));
        }
    }
}
