using System;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.GrainBlend.Outcome;
// WORKING_VALUE: all sample masses and moisture levels.
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2704Tests
    {
        [TestCase(1000, 1200, 2000, 1600, 1400, 3000, Outcome.Success, 1000)]
        [TestCase(1000, 1200, 2000, 1601, 1400, 3000, Outcome.Success, 995)]
        [TestCase(1000, 1200, 70, 1600, 1400, 3000, Outcome.Success, 70)]
        [TestCase(1000, 1200, 500, 1400, 1400, 1150, Outcome.Success, 150)]
        [TestCase(1000, 1400, 500, 1600, 1400, 2000, Outcome.Success, 0)]
        [TestCase(1000, 1401, 500, 1600, 1400, 2000, Outcome.NoSolution, 0)]
        [TestCase(1000, 1200, 500, 1600, 1400, 999, Outcome.NoSolution, 0)]
        [TestCase(0, 1200, 500, 1600, 1400, 2000, Outcome.InvalidInput, 0)]
        [TestCase(1000, 1200, -1, 1600, 1400, 2000, Outcome.InvalidInput, 0)]
        [TestCase(1000, 1200, 500, 1200, 1400, 2000, Outcome.InvalidInput, 0)]
        [TestCase(1000, 1200, 500, 10001, 1400, 2000, Outcome.InvalidInput, 0)]
        [TestCase(1000000000, 0, int.MaxValue, 10000, 5000, int.MaxValue, Outcome.Success, 1000000000)]
        public void ChecksLimits(int mass, int dry, int stock, int wet, int limit,
            int capacity, Outcome expected, int kg)
        {
            var result = GrainBlend.MaxAddition(Feature.LooseBulk, mass, dry, stock, wet, limit, capacity);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.AddedKg, Is.EqualTo(kg));
        }

        [Test]
        public void FitPrecedesInvalidMass()
        {
            Assert.That(GrainBlend.MaxAddition(null, -1, 1200, 2000, 1600, 1400, 3000),
                Is.EqualTo((Outcome.Unknown, 0)));
            Assert.That(GrainBlend.MaxAddition(Feature.None, -1, 1200, 2000, 1600, 1400, 3000),
                Is.EqualTo((Outcome.Incompatible, 0)));
        }

        [Test]
        public void OneMoreKgExceedsLimitDespiteSameRoundedBps()
        {
            int kg = GrainBlend.MaxAddition(Feature.LooseBulk, 1000, 1200, 2000, 1600, 1400, 3000).AddedKg;
            decimal Mean(int x) => (1000m * 1200 + x * 1600) / (1000 + x);
            Assert.That(Mean(kg), Is.EqualTo(1400m));
            Assert.That(Mean(kg + 1), Is.GreaterThan(1400m));
            Assert.That(Math.Round(Mean(kg + 1)), Is.EqualTo(1400m));
        }
    }
}
