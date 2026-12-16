using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.DockEnvelope.Footprint;
using Change = Game.Gameplay.DockApproachTrend.Change;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — synthetic geometry in metres and radians.
    public class B1504Tests
    {
        [Test]
        public void CloserCentreButWorseYawAcrossPiLosesFit()
        {
            var dock = new F(0, 0, Math.PI - .01, 4, 10);
            var before = new F(.5, 0, Math.PI - .02, 2, 8);
            var after = new F(0, 0, -Math.PI + .29, 2, 8);
            var result = DockApproachTrend.Compare(dock, before, after, .125);

            Assert.That(result.Before.DistanceMetres, Is.EqualTo(.5));
            Assert.That(result.After.DistanceMetres, Is.Zero);
            Assert.That(result.DistanceChange, Is.EqualTo(Change.Improved));
            Assert.That(result.Before.AbsoluteYawErrorRadians, Is.EqualTo(.01).Within(1e-12));
            Assert.That(result.After.AbsoluteYawErrorRadians, Is.EqualTo(.30).Within(1e-12));
            Assert.That(result.AngleChange, Is.EqualTo(Change.Worsened));
            Assert.That(result.Before.Fits, Is.True);
            Assert.That(result.After.Fits, Is.False);
        }

        [Test]
        public void ToleranceIncludesCornerButExcludesPositionBeyondEnd()
        {
            var dock = new F(10, 20, 0, 4, 10);
            var edge = new F(11.125, 21.125, 0, 2, 8);
            var outside = new F(11.125, 21.126, 0, 2, 8);
            var result = DockApproachTrend.Compare(dock, edge, outside, .125);

            Assert.That(result.Before.DistanceMetres, Is.EqualTo(1.125 * Math.Sqrt(2)).Within(1e-12));
            Assert.That(result.DistanceChange, Is.EqualTo(Change.Worsened));
            Assert.That(result.AngleChange, Is.EqualTo(Change.Unchanged));
            Assert.That(result.Before.Fits, Is.True);
            Assert.That(result.After.Fits, Is.False);
        }

        [Test]
        public void MissingAndInvalidInputsAreDistinctFromPoorFit()
        {
            var dock = new F(10, 20, 0, 4, 10);
            var edge = new F(11.125, 21.125, 0, 2, 8);
            var invalid = new F(0, 0, double.NaN, 2, 8);
            Assert.Throws<ArgumentNullException>(() => DockApproachTrend.Compare(dock, null, edge, .125));
            Assert.Throws<ArgumentOutOfRangeException>(() => DockApproachTrend.Compare(dock, edge, edge, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DockApproachTrend.Compare(dock, edge, invalid, .125));
            Assert.Throws<ArgumentOutOfRangeException>(() => DockApproachTrend.Compare(default(F), edge, edge, .125));
        }
    }
}
