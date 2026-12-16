using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1008Tests
    {
        // WORKING_VALUE
        [TestCase(null, 0d, false, true, EmptyLegOutcome.Unavailable)]
        [TestCase(null, null, false, false, EmptyLegOutcome.Unavailable)]
        [TestCase(-1d, 10d, false, true, EmptyLegOutcome.Unavailable)]
        [TestCase(0d, 0d, true, true, EmptyLegOutcome.Tie)]
        [TestCase(0d, 10d, true, true, EmptyLegOutcome.ACheaper)]
        public void AvailabilityFollowsEachCost(double? a, double? b, bool hasA, bool hasB,
            EmptyLegOutcome outcome)
        {
            var result = EmptyLegComparison.Calculate(a, b, 30d, 5m);
            Assert.That(result.HasEstimateA, Is.EqualTo(hasA));
            Assert.That(result.HasEstimateB, Is.EqualTo(hasB));
            Assert.That(result.Outcome, Is.EqualTo(outcome));

            var reversed = EmptyLegComparison.Calculate(b, a, 30d, 5m);
            Assert.That(reversed.HasEstimateA, Is.EqualTo(hasB));
            Assert.That(reversed.HasEstimateB, Is.EqualTo(hasA));
            Assert.That(reversed.Outcome, Is.EqualTo(outcome == EmptyLegOutcome.ACheaper
                ? EmptyLegOutcome.BCheaper : outcome));
        }

        [Test]
        public void MissingPriceLeavesBothEstimatesUnavailable()
        {
            var result = EmptyLegComparison.Calculate(10d, 10d, 30d, null);
            Assert.That(result.HasEstimateA, Is.False);
            Assert.That(result.HasEstimateB, Is.False);
            Assert.That(result.Outcome, Is.EqualTo(EmptyLegOutcome.Unavailable));
        }
    }
}
