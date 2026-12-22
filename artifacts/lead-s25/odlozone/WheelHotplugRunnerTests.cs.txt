using System;
using Game.Controls;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Xunit;
using Xunit.Abstractions;

namespace ControlsRunner.Tests
{
    public sealed class WheelHotplugRunnerTests : IDisposable
    {
        readonly ITestOutputHelper output;
        readonly Joystick first = Wheel(1);
        readonly Joystick second = Wheel(2);
        readonly HidWheelDriverInput input;
        readonly DriverInputMixer mixer = new DriverInputMixer();

        public WheelHotplugRunnerTests(ITestOutputHelper output)
        {
            this.output = output;
            var settings = WheelSettings.Defaults();
            settings.SetCalibration(new WheelCalibrationRecord
            {
                profileId = "test-a", hasThrottle = true, throttle = AxisCalibration.Pedal(0f, 1f),
            });
            settings.SetCalibration(new WheelCalibrationRecord
            {
                profileId = "test-b", hasThrottle = true, throttle = AxisCalibration.Pedal(1f, 0f),
            });
            input = new HidWheelDriverInput(settings, new WheelProfileSet
            {
                profiles = new[] { Profile("test-a", 1), Profile("test-b", 2) },
            });
            mixer.Add(input);
        }

        [Fact]
        public void PressedThrottle_Disconnect_OtherProfile_ReturnToFirst()
        {
            InputSystem.Connect(first);
            Sample();
            Value(first, "throttle", 0.75f);
            Value(first, "parking", 1f);
            Value(first, "paddle", 1f);
            var a = Trace("A_pressed");

            InputSystem.Disconnect(first);
            var gap = Trace("no_HID");
            string gapSource = mixer.SteeringSource;

            Value(second, "throttle", 1f);
            Value(second, "parking", 1f);
            Value(second, "paddle", 1f);
            InputSystem.Connect(second);
            var b = Trace("B_released");
            string bProfile = input.Profile?.id;
            Value(second, "throttle", 0.75f);
            var bPressed = Trace("B_pressed");
            Value(second, "parking", 0f);
            Value(second, "paddle", 0f);
            Sample();
            Value(second, "parking", 1f);
            Value(second, "paddle", 1f);
            var fresh = Trace("B_new_edge");

            InputSystem.Disconnect(second);
            Value(first, "throttle", 0.25f);
            InputSystem.Connect(first);
            var returned = Trace("A_returned");
            string returnedProfile = input.Profile?.id;

            Assert.Equal(0.75f, a.Throttle);
            Assert.True(a.ToggleParkingBrake);
            Assert.Equal(1, a.ShiftDelta);
            Assert.Equal(default(DriverIntent), gap);
            Assert.Equal("-", gapSource);
            Assert.Equal("test-b", bProfile);
            Assert.Equal(0f, b.Throttle);
            Assert.Equal(0.25f, bPressed.Throttle);
            Assert.Equal("test-a", returnedProfile);
            Assert.Equal(0.25f, returned.Throttle);
            Assert.Equal((false, 0, false, 0),
                (b.ToggleParkingBrake, b.ShiftDelta, returned.ToggleParkingBrake, returned.ShiftDelta));
            Assert.False(bPressed.ToggleParkingBrake);
            Assert.Equal(0, bPressed.ShiftDelta);
            Assert.True(fresh.ToggleParkingBrake);
            Assert.Equal(1, fresh.ShiftDelta);
        }

        [Fact]
        public void UnrelatedDeviceDoesNotRebindAndReplacementStartsInLowRange()
        {
            InputSystem.Connect(first);
            Sample();
            Value(first, "range", 1f);
            Value(first, "gate", 1f);
            Value(first, "parking", 1f);
            Assert.Equal(2, Sample().TargetGear);

            var other = new InputDevice();
            InputSystem.Connect(other);
            var held = Sample();
            InputSystem.Disconnect(other);
            InputSystem.Disconnect(first);
            InputSystem.Connect(second);
            Value(second, "gate", 1f);
            var replacement = Sample();

            Assert.Equal(0, held.TargetGear);
            Assert.False(held.ToggleParkingBrake);
            Assert.Equal(1, replacement.TargetGear);
        }

        [Fact]
        public void SameDeviceReconnectBetweenSamplesResetsRateAndSuppressesHeldEdge()
        {
            InputSystem.Connect(first);
            Sample();
            InputSystem.Disconnect(first, InputDeviceChange.Disconnected);
            Value(first, "steer", 1f);
            Value(first, "parking", 1f);
            InputSystem.Connect(first, InputDeviceChange.Reconnected);
            var returned = Sample();

            Assert.Same(first, input.Device);
            Assert.True(returned.SteerActive);
            Assert.Equal(0f, input.DeviceRateDegS);
            Assert.False(returned.ToggleParkingBrake);
        }

        DriverIntent Sample() => mixer.Sample(0.02f, default);

        DriverIntent Trace(string phase)
        {
            var intent = Sample();
            output.WriteLine(FormattableString.Invariant(
                $"TRACE,{phase},{input.Profile?.id ?? "-"},{intent.Throttle},{intent.ShiftDelta},{(intent.ToggleParkingBrake ? 1 : 0)}"));
            return intent;
        }

        static Joystick Wheel(int product)
        {
            var device = new Joystick { description = ("Synthetic wheel", $"{{\"vendorId\":1,\"productId\":{product}}}") };
            device.Controls.Add("steer", new AxisControl { Value = 0.5f });
            device.Controls.Add("throttle", new AxisControl());
            foreach (string button in new[] { "parking", "paddle", "range", "gate" })
                device.Controls.Add(button, new ButtonControl());
            return device;
        }

        static void Value(Joystick device, string path, float value) => ((AxisControl)device.Controls[path]).Value = value;

        static WheelDeviceProfile Profile(string id, int product) => new WheelDeviceProfile
        {
            id = id, vendorId = 1, productIds = new[] { product },
            steer = new WheelAxisBinding { control = "steer", calibrated = true },
            throttle = new WheelAxisBinding { control = "throttle" },
            paddleUp = "paddle",
            shifterGates = new[] { "gate" },
            buttons = new[]
            {
                new WheelButtonBinding { control = "parking", action = nameof(WheelAction.ParkingBrake) },
                new WheelButtonBinding { control = "range", action = nameof(WheelAction.RangeToggle) },
            },
        };

        public void Dispose()
        {
            input.Dispose();
            InputSystem.Reset();
        }
    }
}
