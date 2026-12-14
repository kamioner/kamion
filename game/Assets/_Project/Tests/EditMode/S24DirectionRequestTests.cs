using Game.Controls;
using Game.Vehicle.Physics;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class S24DirectionRequestTests
    {
        // WORKING_VALUE: synthetic PC button trace, drivetrain and step parameters.
        const double Limit = 1.0; // Same exclusive boundary as AmtController.Update.

        [TestCase(1, 1.25)]
        [TestCase(-1, -1.25)]
        [TestCase(1, Limit)]
        [TestCase(-1, -Limit)]
        public void RejectedPressMustBeRepeatedAfterStop(int gear, double speed)
        {
            var buttons = new ButtonEdges(1);
            var original = gear > 0 ? GearSelector.Drive : GearSelector.Reverse;
            var target = gear > 0 ? GearSelector.Reverse : GearSelector.Drive;
            var selector = original;
            var engine = new Engine(new EngineDefinition
            {
                torqueCurveRpm = new[] { 600d, 2100d }, torqueCurveNm = new[] { 1000d, 800d },
                dragCurveRpm = new[] { 600d, 2100d }, dragCurveNm = new[] { 10d, 20d }
            });
            var amt = new AmtController(new GearboxDefinition
            {
                forwardRatios = new[] { 12d, 9d, 6d, 4d }, maxLaunchGear = 3
            }, 3);
            amt.ForceState(gear, false);

            void Sample(bool down, double v, DirectionRejection reason, bool accepted = false)
            {
                var before = selector;
                int priorGear = amt.Gear;
                bool edge = buttons.Pressed(0, down);
                var result = DirectionRequest.Evaluate(selector, target, edge, v, Limit);
                selector = result.Command ?? selector;
                var input = new DriverInput { Selector = selector, ManualMode = true, Brake = 1 };
                amt.Update(0.01, input, v, v / 0.5 * 3, engine, 40000, 0, 0.5);
                TestContext.WriteLine($"v={v} down={down} edge={edge} {result.Rejection} {before}/{priorGear} -> {selector}/{amt.Gear}");
                Assert.AreEqual(reason, result.Rejection);
                Assert.AreEqual(accepted, result.Command.HasValue);
                Assert.AreEqual(accepted ? target : original, selector);
                Assert.AreEqual(accepted ? -gear : gear, amt.Gear);
            }

            Sample(true, speed, DirectionRejection.SpeedLimit);
            Sample(true, 0, DirectionRejection.None);
            Sample(false, 0, DirectionRejection.None);
            Sample(true, 0, DirectionRejection.None, true);
        }

        [Test]
        public void UsesProvidedLimitAndAllowsNeutralAtSpeed()
        {
            const double lowerLimit = 0.5;
            foreach (double sign in new[] { -1d, 1d })
            {
                var target = sign > 0 ? GearSelector.Reverse : GearSelector.Drive;
                var result = DirectionRequest.Evaluate(GearSelector.Neutral, target, true, sign * lowerLimit, lowerLimit);
                Assert.IsNull(result.Command);
                Assert.AreEqual(DirectionRejection.SpeedLimit, result.Rejection);
                Assert.AreEqual(target, DirectionRequest.Evaluate(GearSelector.Neutral, target, true,
                    sign * 0.49, lowerLimit).Command);
                Assert.AreEqual(GearSelector.Neutral, DirectionRequest.Evaluate(target, GearSelector.Neutral,
                    true, sign * 5, lowerLimit).Command);
            }
        }
    }
}
