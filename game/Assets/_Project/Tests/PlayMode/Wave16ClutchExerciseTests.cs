using System;
using System.IO;
using Game.Gameplay;
using Game.Vehicle.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave16ClutchExerciseTests
    {
        // WORKING_VALUE: synthetic pedal, speed and slip power; thermal state from the real AMT.
        static AmtController Create()
        {
            var amt = new AmtController(new GearboxDefinition { forwardRatios = new[] { 10d } }, 3);
            amt.ForceState(1, false);
            return amt;
        }

        [Test]
        public void TraceMatchesThermalStepsAndRetryKeepsHeat()
        {
            var amt = Create();
            amt.UpdateClutchThermal(5000, 1);
            var trial = new ClutchExercise.Trial();
            trial.Begin(amt, 0);
            double initial = amt.ClutchEnergyJ, peak = amt.ClutchTempC;
            double creepEnd = 0, stopStart = 0, stopPeak = 0;
            string dir = Path.Combine(Application.dataPath, "../../artifacts/codex-g16-sprzeglo-s25");
            Directory.CreateDirectory(dir);
            using var trace = new StreamWriter(Path.Combine(dir, "WORKING_VALUE.csv"));
            trace.WriteLine("s,kmh,slipW,ClutchEnergyJ,ClutchTempC,stageAfter");
            trace.WriteLine(FormattableString.Invariant($"0,0,0,{initial:R},{peak:R},Creep"));
            for (int i = 1; i <= 350; i++)
            {
                double speed = i <= 150 ? 2 : i <= 200 ? 1 : 0;
                double watts = i <= 100 ? 10000 : i <= 150 ? 0 : i <= 200 ? 1000 : 0;
                var input = i <= 150 ? new DriverInput { Throttle = .05 } : new DriverInput { Brake = 1 };
                amt.UpdateClutchThermal(watts, .02);
                peak = Math.Max(peak, amt.ClutchTempC);
                trial.Observe(amt, i * .02, speed, input);
                trace.WriteLine(FormattableString.Invariant($"{i * .02:R},{speed},{watts},{amt.ClutchEnergyJ:R},{amt.ClutchTempC:R},{trial.Stage}"));
                if (i == 150)
                {
                    creepEnd = amt.ClutchEnergyJ;
                    Assert.AreEqual(peak, trial.Creep.PeakC);
                    Assert.AreEqual(creepEnd - initial, trial.Creep.EnergyJ);
                }
                if (i == 200)
                {
                    stopStart = amt.ClutchEnergyJ;
                    stopPeak = amt.ClutchTempC;
                }
            }
            Assert.AreEqual(ClutchExercise.Phase.Done, trial.Stage);
            Assert.AreEqual(amt.ClutchEnergyJ - stopStart, trial.Stop.EnergyJ);
            Assert.AreEqual(stopPeak, trial.Stop.PeakC);
            Assert.AreEqual(peak, trial.Total.PeakC);
            Assert.AreEqual(amt.ClutchEnergyJ - initial, trial.Total.EnergyJ);
            double hot = amt.ClutchTempC;
            trial.Begin(amt, 7);
            Assert.AreEqual(hot, amt.ClutchTempC);
            Assert.AreEqual(hot, trial.Total.PeakC);
            Assert.AreEqual(0, trial.Total.EnergyJ);
            Assert.AreEqual(0, trial.Creep.EnergyJ);
            Assert.AreEqual(0, trial.Stop.PeakC);
        }

        [TestCase(0)]
        [TestCase(-2)]
        [TestCase(6)]
        public void InvalidSpeedBreaksWindowAndDuplicateTimeDoesNotCount(double speed)
        {
            var amt = Create();
            var trial = new ClutchExercise.Trial();
            trial.Begin(amt, 0);
            var pedal = new DriverInput { Throttle = .05 };
            trial.Observe(amt, 1, 2, pedal);
            trial.Observe(amt, 1, speed, pedal);
            Assert.AreEqual(1, trial.Elapsed);
            trial.Observe(amt, 2, speed, pedal);
            Assert.AreEqual(0, trial.Elapsed);
            trial.Observe(amt, 4, 2, pedal);
            Assert.AreEqual(ClutchExercise.Phase.Creep, trial.Stage);
            trial.Observe(Create(), 0, 2, pedal);
            Assert.AreEqual(0, trial.Elapsed);
        }
    }
}
