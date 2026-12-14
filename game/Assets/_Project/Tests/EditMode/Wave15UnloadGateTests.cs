using Game.Gameplay;
using NUnit.Framework;
using Result = Game.Gameplay.UnloadGate.Result;

namespace Game.Tests
{
    public sealed class Wave15UnloadGateTests
    {
        // WORKING_VALUE: synthetic signals, independent of the scene and vehicle tuning.
        [TestCase(true, true, true, true, Result.Ready)]
        [TestCase(false, true, true, true, Result.WrongDock)]
        [TestCase(true, false, true, true, Result.OutsideEnvelope)]
        [TestCase(true, true, false, true, Result.Moving)]
        [TestCase(true, true, true, false, Result.ParkingBrakeReleased)]
        [TestCase(false, false, false, false, Result.WrongDock)]
        [TestCase(true, false, false, false, Result.OutsideEnvelope)]
        [TestCase(true, true, false, false, Result.Moving)]
        public void ReportsFirstUnmetCondition(bool matches, bool inside, bool stopped, bool brake, Result expected)
        {
            Assert.That(UnloadGate.Evaluate(matches, inside, stopped, brake), Is.EqualTo(expected));
        }

        [Test]
        public void RollingAgainRevokesReadinessEvenWithParkingBrakeEngaged()
        {
            Assert.That(UnloadGate.Evaluate(true, true, true, true), Is.EqualTo(Result.Ready));
            Assert.That(UnloadGate.Evaluate(true, true, false, true), Is.EqualTo(Result.Moving));
        }
    }
}
