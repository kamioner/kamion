using Game.Gameplay;
using Game.Vehicle.Physics;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave16ShiftFeedbackTests
    {
        // WORKING_VALUE: synthetic drivetrain and driver inputs.
        AmtController _amt;
        Engine _engine;

        [SetUp]
        public void SetUp()
        {
            _amt = new AmtController(new GearboxDefinition
            {
                forwardRatios = new[] { 12d, 9d, 6d, 4d }, maxLaunchGear = 3
            }, 3);
            _amt.ForceState(3, true);
            _engine = new Engine(new EngineDefinition
            {
                torqueCurveRpm = new[] { 600d, 2100d }, torqueCurveNm = new[] { 1000d, 800d },
                dragCurveRpm = new[] { 600d, 2100d }, dragCurveNm = new[] { 10d, 20d },
                maxRpm = 2040 // 1360 rpm round-trips exactly and gives 2040 rpm in second.
            });
        }

        void Tick(double rpm, bool down = false, bool up = false, bool manual = true)
        {
            var input = new DriverInput
            {
                Selector = GearSelector.Drive, ManualMode = manual, ShiftDown = down, ShiftUp = up
            };
            _engine.Omega = rpm * MathUtil.RpmToRadS;
            _amt.Update(0.01, input, 10, 20, _engine, 40000, 0, 0.5);
        }

        [Test]
        public void RefusalSurvivesHeldButtonAndReleaseUntilAcceptedDownshift()
        {
            // EditMode references Gameplay but has no direct Game.UI reference.
            var sample = typeof(ShiftFeedback).GetMethod(nameof(ShiftFeedback.Sample));
            var args = new object[] { _amt, null };
            Tick(1600);
            Assert.AreEqual(0, _amt.RejectedShiftCount);
            Assert.AreEqual(string.Empty, sample.Invoke(null, args));
            Tick(1600, down: true);
            Assert.AreEqual(1, _amt.RejectedShiftCount);
            Assert.AreEqual(ShiftRejection.RpmTooHigh, _amt.LastShiftRejection);
            StringAssert.Contains("Za wysokie", (string)sample.Invoke(null, args));
            Tick(1200, down: true);
            Tick(1200);
            Assert.AreEqual(1, _amt.RejectedShiftCount);
            Assert.AreEqual(0, _amt.ShiftCount);
            Assert.AreEqual(3, _amt.Gear);
            Assert.AreEqual(18, _amt.TotalRatio);
            StringAssert.Contains("Za wysokie", (string)sample.Invoke(null, args));
            Tick(1200, down: true);
            Assert.AreEqual(1, _amt.RejectedShiftCount);
            Assert.AreEqual(1, _amt.ShiftCount);
            Assert.AreEqual(2, _amt.TargetGear);
            Assert.AreEqual(9, _amt.GearRatio(_amt.TargetGear));
            Assert.AreEqual(ShiftRejection.None, _amt.LastShiftRejection);
            Assert.AreEqual(string.Empty, sample.Invoke(null, args));
        }

        [TestCase(1360, 2, 0)]
        [TestCase(1361, 3, 1)]
        public void DownshiftLimitIsInclusive(int rpm, int target, int rejected)
        {
            Tick(rpm, down: true);
            Assert.AreEqual(target, _amt.TargetGear);
            Assert.AreEqual(rejected, _amt.RejectedShiftCount);
        }

        [Test]
        public void LowRpmUpshiftHasDistinctReasonAndAutoClearsIt()
        {
            Tick(1000, up: true);
            Assert.AreEqual(ShiftRejection.RpmTooLow, _amt.LastShiftRejection);
            Assert.AreEqual(1, _amt.RejectedShiftCount);
            Tick(1200, manual: false);
            Assert.AreEqual(ShiftRejection.None, _amt.LastShiftRejection);
        }
    }
}
