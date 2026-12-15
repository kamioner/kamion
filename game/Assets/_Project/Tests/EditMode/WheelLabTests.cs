#if UNITY_EDITOR
using Game.Controls;
using NUnit.Framework;

namespace Game.Tests
{
    public class WheelLabTests
    {
        [TestCase(0xc24f, "lg-g29", false)]
        [TestCase(0xc24f, "lg-g29", true)]
        [TestCase(0xc260, "lg-g29", false)]
        [TestCase(0xc262, "lg-g920", true)]
        [TestCase(0xc262, "lg-g920", false)]
        public void Report(int pid, string profile, bool raw)
        {
            using var device = new SyntheticWheel(pid, raw);
            using var input = new HidWheelDriverInput();
            var intent = new DriverIntent();
            device.Send(128, 255, 255, 255);
            input.Sample(.01f, default, ref intent);
            Assert.AreEqual(profile, input.Profile?.id);
            Assert.AreEqual(900f, input.RangeDeg);
            Assert.AreEqual(0, intent.Throttle);
            if (!raw || pid == 0xc262) device.Send(128, 0, 255, 255);
            else device.Send(128, 255, 255, 0);
            input.Sample(.01f, default, ref intent);
            Assert.Greater(intent.Throttle, .9f);
            Assert.Zero(intent.Brake);
            Assert.Zero(intent.Clutch);
            if (!raw || pid == 0xc24f) device.Send(128, 255, 0, 255);
            else device.Send(128, 255, 255, 0);
            input.Sample(.01f, default, ref intent);
            Assert.Greater(intent.Brake, .9f);
            Assert.Zero(intent.Throttle);
            Assert.Zero(intent.Clutch);
            device.Send(255, 0, 0, 0, 1u << 4);
            input.Sample(.01f, default, ref intent);
            Assert.Greater(intent.Steer, .9f);
            Assert.Greater(intent.Throttle, .9f);
            Assert.Greater(intent.Brake, .9f);
            Assert.Greater(intent.Clutch, .9f);
            Assert.AreEqual(1, intent.ShiftDelta);
            device.Send(128, 255, 255, 255, 1u << (pid == 0xc262 ? 11 : 18));
            intent = default;
            input.Sample(.01f, default, ref intent);
            Assert.AreEqual(SelectorRequest.Reverse, intent.Selector);
        }

        [Test]
        public void CaptureAndRestore()
        {
            using var device = new SyntheticWheel(0xc24f);
            var settings = WheelSettings.Defaults();
            using var preview = new PedalPreview(settings, WheelProfiles.LoadDefault());
            void Send(byte x, byte pedal)
            {
                device.Send(x, pedal, pedal, pedal);
                preview.Read(out _, out _, out _);
            }
            Send(128, 255);
            Assert.False(preview.Capture());
            Send(0, 0);
            Send(255, 255);
            Send(128, 255);
            Assert.True(preview.Capture());
            var record = WheelSettings.FromJson(settings.ToJson()).CalibrationFor("lg-g29");
            Assert.True(record.hasSteer && record.hasThrottle && record.hasBrake && record.hasClutch);
            Assert.Zero(WheelAxisMath.Steer(record.steer.rawCentre, record.steer));
        }

        [Test]
        public void CurveAndDeadZonePersist()
        {
            var w = new WheelSettings { progressive = true, pedalDead = .2f };
            var saved = WheelSettings.FromJson(w.ToJson());
            Assert.AreEqual(0, saved.Shape(.1f));
            Assert.AreEqual(.25f, saved.Shape(.6f), .0001f);
        }

        [Test]
        public void CombinedPedalsDetectedDuringSweep()
        {
            using var device = new SyntheticWheel(0xc24f);
            var settings = WheelSettings.Defaults();
            using var preview = new PedalPreview(settings, WheelProfiles.LoadDefault());
            foreach (byte value in new byte[] { 128, 0, 255, 128 })
            {
                device.Send(value, value, 255, 255);
                preview.Read(out _, out _, out _);
            }
            Assert.True(preview.Capture());
            Assert.True(settings.combinedAxis);
        }

        [Test]
        public void GripAndSpeed()
        {
            var model = new ForceFeedbackModel();
            float Torque(float kmh, float trail)
            {
                model.Step(.01f, new ForceFeedbackInputs { Active = true, ForwardSpeed = kmh / 3.6f,
                    SteeringRatio = 20, AligningTorqueNm = -trail * 1000, LateralN = trail > 0 ? 1000 : 0 }, null);
                return model.AligningNm;
            }
            Assert.AreEqual(0, Torque(0, .05f));
            float city = Torque(30, .05f);
            Assert.Less(city, 0);
            Assert.Less(Torque(80, .05f), city);
            Assert.AreEqual(0, Torque(80, 0));
        }
    }
}
#endif
