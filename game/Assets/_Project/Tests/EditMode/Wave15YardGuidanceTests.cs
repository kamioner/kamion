using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave15YardGuidanceTests
    {
        // WORKING_VALUE: syntetyczne ID i odległości od granic obu stref w metrach.
        const string Bay = "R-07";

        [Test]
        public void LeavingWithoutDeliveryRestoresRoadGoalAndAllowsReentry()
        {
            Check(-2, -12, YardCue.RoadGoal, null);
            Check(1, -9, YardCue.FindBay, Bay);
            Check(11, 1, YardCue.StopAtBay, Bay);
            Check(9, -1, YardCue.FindBay, Bay);
            Check(-1, -11, YardCue.RoadGoal, null);
            Check(1, -9, YardCue.FindBay, Bay);
        }

        [TestCase(0, -10, YardCue.RoadGoal)]
        [TestCase(0.01, -9.99, YardCue.FindBay)]
        [TestCase(9.99, -0.01, YardCue.FindBay)]
        [TestCase(10, 0, YardCue.StopAtBay)]
        [TestCase(-1, 1, YardCue.RoadGoal)]
        [TestCase(double.NaN, 1, YardCue.RoadGoal)]
        [TestCase(double.PositiveInfinity, 1, YardCue.RoadGoal)]
        [TestCase(5, double.NaN, YardCue.FindBay)]
        [TestCase(5, double.PositiveInfinity, YardCue.FindBay)]
        public void ZoneBoundariesAndInvalidReadings(double yard, double bay, YardCue expected)
        {
            Check(yard, bay, expected, expected == YardCue.RoadGoal ? null : Bay);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void MissingBayCannotPromptStop(string id)
        {
            var result = YardGuidance.Evaluate(11, 1, id);
            Assert.That(result.Code, Is.EqualTo(YardCue.RoadGoal));
            Assert.That(result.BayId, Is.Null);
        }

        [Test]
        public void GuidanceOnlyOffersDirections()
        {
            CollectionAssert.AreEquivalent(new[] { YardCue.RoadGoal, YardCue.FindBay, YardCue.StopAtBay },
                Enum.GetValues(typeof(YardCue)));
        }

        static void Check(double yard, double bay, YardCue code, string id)
        {
            var result = YardGuidance.Evaluate(yard, bay, Bay);
            Assert.That(result.Code, Is.EqualTo(code));
            Assert.That(result.BayId, Is.EqualTo(id));
        }
    }
}
