using System;
using Game.Vehicle.Physics;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave13hamowanieTests
    {
        const double Dt = 0.01; // VehicleLabTests
        const double Deceleration = 5; // m/s², synthetic WORKING_VALUE

        [TestCase(60, 0.0)]
        [TestCase(60, 0.1)]
        [TestCase(60, 0.9)]
        [TestCase(72, 0.0)]
        [TestCase(72, 0.1)]
        [TestCase(72, 0.9)]
        [TestCase(80, 0.0)]
        [TestCase(80, 0.1)]
        [TestCase(80, 0.9)]
        public void LinearStopAcrossHoldThreshold(int kmh, double phase)
        {
            // Shift the continuous onset inside a fixed sampling interval.
            double v0 = kmh / 3.6;
            double onset = (2 + phase) * Dt;
            var pilot = new StraightRunPilot { TargetKmh = kmh, SettleSeconds = Dt, HoldSeconds = onset };
            var input = new DriverInput();
            pilot.Begin(0, 0, 0, 1, Dt);
            pilot.Step(Dt, 0, 0, 0, 1, 0, ref input);
            pilot.Step(Dt, 0, 0, 0, 1, v0, ref input);
            Assert.AreEqual(StraightRunPhase.Hold, pilot.Phase);

            double duration = v0 / Deceleration;
            double expected = v0 * v0 / (2 * Deceleration);
            for (int i = 1; i <= Math.Ceiling((onset + duration) / Dt); i++)
            {
                double time = i * Dt;
                double t = Math.Min(duration, Math.Max(0, time - onset));
                double v = v0 - Deceleration * t;
                double z = v0 * Math.Min(time, onset) + (v0 + v) * t / 2;
                pilot.Step(Dt, 0, z, 0, 1, v, ref input);

                if (i == Math.Ceiling(onset / Dt))
                {
                    Assert.AreEqual(StraightRunPhase.Brake, pilot.Phase);
                    Assert.AreEqual(v * 3.6, pilot.Result.BrakeSpeedKmh, 1e-9);
                }
                // Every prefix above the pilot's standstill threshold is an unfinished trial.
                if (v >= 0.05)
                {
                    Assert.IsFalse(pilot.Result.Complete);
                    Assert.IsTrue(double.IsNaN(pilot.Result.StopDistance));
                }
            }

            Assert.IsTrue(pilot.Result.Complete);
            Assert.AreEqual(StraightRunPhase.Stopped, pilot.Phase);
            Assert.AreEqual(expected, pilot.Result.StopDistance, v0 * Dt);
            TestContext.WriteLine($"expected={expected:F6} measured={pilot.Result.StopDistance:F6} tolerance={v0 * Dt:F6} m");
        }
    }
}
