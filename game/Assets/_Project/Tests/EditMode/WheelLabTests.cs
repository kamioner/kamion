#if UNITY_EDITOR
using Game.Controls;
using NUnit.Framework;

namespace Game.Tests
{
    public class WheelLabTests
    {
        [TestCase(0xc24f, "lg-g29")]
        [TestCase(0xc262, "lg-g920")]
        public void Report(int pid, string profile)
        {
            using var device = new SyntheticWheel(pid);
            using var input = new HidWheelDriverInput();
            var intent = new DriverIntent();
            device.Send(128, 255, 255, 255);
            input.Sample(.01f, default, ref intent);
            Assert.AreEqual(profile, input.Profile?.id);
            Assert.AreEqual(900f, input.RangeDeg);
            Assert.AreEqual(0, intent.Throttle);
            device.Send(255, 0, 0, 0, 1u << 4);
            input.Sample(.01f, default, ref intent);
            Assert.Greater(intent.Steer, .9f);
            Assert.Greater(intent.Throttle, .9f);
            Assert.Greater(intent.Brake, .9f);
            Assert.Greater(intent.Clutch, .9f);
            Assert.AreEqual(1, intent.ShiftDelta);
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
