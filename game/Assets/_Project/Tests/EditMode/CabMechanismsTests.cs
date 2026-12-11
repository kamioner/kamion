using Game.Controls;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class CabMechanismsTests
    {
        const float WiperTolerance = 2e-6f;

        [Test]
        public void Wipers_WaitInIntermittent_KeepStrokeSpeed_ParkWhenSwitchedOff()
        {
            var drive = new WiperDrive();
            drive.Step(3f);
            Assert.AreEqual(0, drive.Starts);
            drive.CycleMode();
            drive.Step(WiperDrive.SlowSeconds / 2f);
            Assert.AreEqual(WiperMode.Intermittent, drive.Mode);
            Assert.AreEqual(1, drive.Starts);
            Assert.AreEqual(0.5f, drive.Phase, 1e-5f);
            var left = WiperDrive.Rotation(drive.Phase, WiperDrive.LeftSweepDegrees);
            var right = WiperDrive.Rotation(drive.Phase, WiperDrive.RightSweepDegrees);
            Assert.That(Quaternion.Angle(left, Quaternion.identity), Is.EqualTo(72f).Within(0.001f));
            Assert.That(Quaternion.Angle(right, Quaternion.identity),
                Is.EqualTo(95f).Within(0.001f));
            Assert.Greater((left * Vector3.forward).x, 0f);
            Assert.Greater((right * Vector3.forward).x, 0f);
            drive.Step(WiperDrive.SlowSeconds / 2f);
            Assert.AreEqual(1, drive.Parks);
            drive.Step(WiperDrive.IntermittentPause / 2f);
            Assert.AreEqual(1, drive.Starts);
            drive.Step(WiperDrive.IntermittentPause / 2f);
            Assert.AreEqual(2, drive.Starts);

            drive.CycleMode();
            Assert.AreEqual(WiperMode.Slow, drive.Mode);
            drive.Step(WiperDrive.SlowSeconds);
            Assert.AreEqual(3, drive.Starts);
            drive.CycleMode();
            Assert.AreEqual(WiperMode.Fast, drive.Mode);
            drive.Step(WiperDrive.FastSeconds);
            Assert.AreEqual(3, drive.Starts, "the active slow stroke still has time left");
            drive.Step(WiperDrive.SlowSeconds - WiperDrive.FastSeconds);
            Assert.AreEqual(4, drive.Starts);
            Assert.AreEqual(WiperDrive.FastSeconds, drive.CycleSeconds);
            drive.Step(WiperDrive.FastSeconds / 2f);
            drive.CycleMode();
            Assert.AreEqual(WiperMode.Off, drive.Mode);
            Assert.AreEqual(0.5f, drive.Phase, 1e-5f);
            drive.Step(WiperDrive.FastSeconds / 2f);
            drive.Step(5f);
            Assert.AreEqual(0f, drive.Phase);
            Assert.AreEqual(4, drive.Starts);
            Assert.AreEqual(4, drive.Parks);
        }

        [TestCase(0.125f, 0.125f)]
        [TestCase(0.0625f, 0.1875f)]
        public void Wipers_FastB181PartitionsAgreeAfterSharedStart(float first, float second)
        {
            var drive = StartWipers(WiperMode.Fast);
            drive.Step(0.01f);
            for (int i = 0; i < 48; i++)
            {
                drive.Step(first);
                drive.Step(second);
            }

            AssertWipers(drive, WiperMode.Fast, 16, 15, 0.0125f, 0.01f, WiperDrive.FastSeconds);
        }

        [TestCase(WiperMode.Slow, 50, 10)]
        [TestCase(WiperMode.Slow, 60, 10)]
        [TestCase(WiperMode.Fast, 50, 15)]
        [TestCase(WiperMode.Fast, 60, 15)]
        public void Wipers_NominalFrameRatesReachSameParkBoundary(WiperMode mode, int hz, int parks)
        {
            var drive = StartWipers(mode);
            var single = StartWipers(mode);
            float cycle = mode == WiperMode.Fast ? WiperDrive.FastSeconds : WiperDrive.SlowSeconds;
            float dt = 1f / hz;
            for (int i = 0; i < 12 * hz; i++)
                drive.Step(dt);
            single.Step(12f);

            AssertWipers(drive, mode, parks + 1, parks, 0f, 0f, cycle);
            AssertWipers(single, mode, parks + 1, parks, 0f, 0f, cycle);

            drive.Step(cycle / 4f);
            single.Step(cycle / 4f);
            AssertWipers(drive, mode, parks + 1, parks, 0.25f, cycle / 4f, cycle);
            AssertWipers(single, mode, parks + 1, parks, 0.25f, cycle / 4f, cycle);
        }

        [Test]
        public void Wipers_ExactParkStartsNextFastCycleAtRest()
        {
            var drive = StartWipers(WiperMode.Fast);
            drive.Step(WiperDrive.FastSeconds);

            AssertWipers(drive, WiperMode.Fast, 2, 1, 0f, 0f, WiperDrive.FastSeconds);
            Assert.That(drive.Phase, Is.Zero);
            Assert.That(drive.SecondsSincePark, Is.Zero);
            Assert.That(WiperDrive.Rotation(drive.Phase, WiperDrive.LeftSweepDegrees), Is.EqualTo(Quaternion.identity));
        }

        [Test]
        public void Wipers_IntermittentLongStepCrossesMultipleDwellsAndKeepsRemainder()
        {
            var drive = StartWipers(WiperMode.Intermittent);
            drive.Step(8f);

            const float phase = 2f / 3f;
            AssertWipers(drive, WiperMode.Intermittent, 3, 2, phase, 3.2f, WiperDrive.SlowSeconds);
            drive.Step(0.4f);
            AssertWipers(drive, WiperMode.Intermittent, 3, 3, 0f, 0f, WiperDrive.SlowSeconds);
            drive.Step(WiperDrive.IntermittentPause);
            AssertWipers(drive, WiperMode.Intermittent, 4, 3, 0f, WiperDrive.IntermittentPause, WiperDrive.SlowSeconds);
        }

        [TestCase(1)]
        [TestCase(8)]
        public void Wipers_OffFinishesTheActiveCycleAndKeepsParkAge(int steps)
        {
            var drive = StartWipers(WiperMode.Fast);
            drive.Step(WiperDrive.FastSeconds / 2f);
            drive.CycleMode();
            Assert.That(drive.Phase, Is.EqualTo(0.5f).Within(WiperTolerance));
            for (int i = 0; i < steps; i++)
                drive.Step(1f / steps);

            AssertWipers(drive, WiperMode.Off, 1, 1, 0f, 0.6f, WiperDrive.FastSeconds);
        }

        static WiperDrive StartWipers(WiperMode mode)
        {
            var drive = new WiperDrive();
            while (drive.Mode != mode)
                drive.CycleMode();
            return drive;
        }

        static void AssertWipers(WiperDrive drive, WiperMode mode, int starts, int parks, float phase,
            float sincePark, float cycle)
        {
            TestContext.WriteLine(System.FormattableString.Invariant(
                $"mode={drive.Mode}, starts={drive.Starts}, parks={drive.Parks}, phase={drive.Phase:R}, sincePark={drive.SecondsSincePark:R}"));
            Assert.That(drive.Mode, Is.EqualTo(mode));
            Assert.That(drive.Starts, Is.EqualTo(starts));
            Assert.That(drive.Parks, Is.EqualTo(parks));
            Assert.That(drive.Phase, Is.EqualTo(phase).Within(WiperTolerance));
            Assert.That(drive.SecondsSincePark, Is.EqualTo(sincePark).Within(WiperTolerance));
            Assert.That(drive.CycleSeconds, Is.EqualTo(cycle));
            Assert.That(drive.PreviousCycleSeconds, Is.EqualTo(cycle));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.25f, 0.5f)]
        [TestCase(0.5f, 1f)]
        [TestCase(0.75f, 0.5f)]
        [TestCase(1f, 0f)]
        public void WindscreenSweepFractionMatchesBothBladeAngles(float phase, float expected)
        {
            float maskFraction = WiperDrive.StrokeFraction(phase);
            Assert.That(maskFraction, Is.EqualTo(expected).Within(1e-6f));
            foreach (float sweep in new[] { WiperDrive.LeftSweepDegrees, WiperDrive.RightSweepDegrees })
            {
                var rotation = WiperDrive.Rotation(phase, sweep);
                Assert.That(Quaternion.Angle(rotation, Quaternion.identity), Is.EqualTo(sweep * maskFraction).Within(0.001f));
            }
        }

        [Test]
        public void WindscreenRetainsLastStrokeAcrossParkAndSpeedChange()
        {
            var drive = new WiperDrive();
            Assert.IsTrue(float.IsPositiveInfinity(drive.SecondsSincePark));
            drive.CycleMode();
            drive.Step(WiperDrive.SlowSeconds / 2f);
            drive.CycleMode();
            drive.CycleMode();
            drive.Step(WiperDrive.SlowSeconds / 2f + 0.05f);
            Assert.That(drive.Phase, Is.EqualTo(0.05f / WiperDrive.FastSeconds).Within(WiperTolerance));
            Assert.That(drive.CycleSeconds, Is.EqualTo(WiperDrive.FastSeconds));
            Assert.That(drive.PreviousCycleSeconds, Is.EqualTo(WiperDrive.SlowSeconds));
            Assert.That(drive.SecondsSincePark, Is.EqualTo(0.05f).Within(1e-6f));
            drive.Step(0.10f);
            Assert.That(drive.SecondsSincePark, Is.EqualTo(0.15f).Within(1e-6f));
        }

        [Test]
        public void Wipers_StableBindingIsExposedInBothMaps()
        {
            using var actions = new DrivingActions();
            const string action = DrivingActionCatalog.CycleWipers;
            Assert.AreEqual("<Keyboard>/u", actions.EffectivePath(DrivingActionCatalog.KeyboardMap, action, 0));
            actions.SetOverride(DrivingActionCatalog.GamepadMap, action, 0, "<Gamepad>/rightShoulder");
            string stored = actions.SaveOverrides();
            using var restored = new DrivingActions();
            Assert.IsTrue(restored.LoadOverrides(stored));
            Assert.AreEqual("<Gamepad>/rightShoulder", restored.EffectivePath(DrivingActionCatalog.GamepadMap, action, 0));
        }

        sealed class FixedRandom : System.Random
        {
            public double Roll;
            public int Calls;
            public override double NextDouble() { Calls++; return Roll; }
        }

        [TestCase(0f, 0.4f, 0.45f, false)]
        [TestCase(15f, 0.4f, 0.45f, false)]
        [TestCase(24f, 0.4f, 0.45f, false)]
        [TestCase(8f, 0.1f, 0.45f, false)]
        [TestCase(8f, 0.9f, 0.45f, false)]
        [TestCase(8f, 0.4f, 0f, false)]
        [TestCase(8f, 0.4f, 1f, false)]
        [TestCase(8f, 0.4f, 0.45f, true)]
        public void BrakeSqueal_InvalidConditionsDoNotDraw(float speed, float pressure, float demand, bool inhibited)
        {
            var gate = new BrakeSquealGate();
            var random = new FixedRandom();
            Assert.IsFalse(gate.Step(1f, speed, pressure, demand, inhibited, random));
            Assert.AreEqual(0, random.Calls);
        }

        [Test]
        public void BrakeSqueal_RequiresDwell_RollsOncePerApplication_AndHasCooldown()
        {
            var gate = new BrakeSquealGate();
            var random = new FixedRandom { Roll = 0.9 };
            Assert.IsFalse(gate.Step(0.05f, 8f, 0.4f, 0.45f, false, random));
            Assert.AreEqual(0, random.Calls);
            Assert.IsFalse(gate.Step(0.05f, 8f, 0.4f, 0.45f, false, random));
            random.Roll = 0.1;
            Assert.IsFalse(gate.Step(1f, 8f, 0.4f, 0.45f, false, random), "no reroll while the brake stays applied");
            Assert.AreEqual(1, random.Calls);
            gate.Step(0.1f, 8f, 0.4f, 0f, false, random);
            Assert.IsTrue(gate.Step(0.11f, -8f, 0.4f, 0.45f, false, random), "reverse also rolls");
            gate.Step(0.1f, 8f, 0.4f, 0f, false, random);
            Assert.IsFalse(gate.Step(0.11f, 8f, 0.4f, 0.45f, false, random));
            Assert.AreEqual(2, random.Calls, "cooldown consumed the attempt without a roll");
            gate.Step(3f, 8f, 0.4f, 0f, false, random);
            Assert.IsTrue(gate.Step(0.11f, 8f, 0.4f, 0.45f, false, random));
            Assert.AreEqual(3, random.Calls);
        }
    }
}
