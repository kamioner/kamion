using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.DairyPrecool.Outcome;

// WORKING_VALUE: all sample inputs.
namespace Game.Tests.EditMode
{
    public class B2603Tests
    {
        private const Feature Full = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void Exact()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 10, 100, 90, 124, 20),
                Is.EqualTo((Outcome.Scheduled, (long?)4, (long?)104)));
        }

        [Test]
        public void Short()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 10, 100, 90, 123, 20),
                Is.EqualTo((Outcome.NoWindow, (long?)4, (long?)null)));
        }

        [Test]
        public void Unknown()
        {
            Assert.That(DairyPrecool.Plan(null, 71, 40, 10, 100, 90, 124, 20),
                Is.EqualTo((Outcome.Unknown, (long?)null, (long?)null)));
        }

        [Test]
        public void Pallets()
        {
            Assert.That(DairyPrecool.Plan(Feature.Pallets, 71, 40, 10, 100, 90, 124, 20),
                Is.EqualTo((Outcome.Incompatible, (long?)null, (long?)null)));
        }

        [Test]
        public void ZeroRate()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 0, 100, 90, 124, 20),
                Is.EqualTo((Outcome.InvalidInput, (long?)null, (long?)null)));
        }

        [Test]
        public void NegativeRate()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, -1, 100, 90, 124, 20),
                Is.EqualTo((Outcome.InvalidInput, (long?)null, (long?)null)));
        }

        [Test]
        public void Empty()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 10, 100, 124, 124, 20),
                Is.EqualTo((Outcome.InvalidInput, (long?)null, (long?)null)));
        }

        [Test]
        public void Duration()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 10, 100, 90, 124, 0),
                Is.EqualTo((Outcome.InvalidInput, (long?)null, (long?)null)));
        }

        [Test]
        public void Epoch()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 10, -1, 90, 124, 20),
                Is.EqualTo((Outcome.InvalidInput, (long?)null, (long?)null)));
        }

        [Test]
        public void Cold()
        {
            Assert.That(DairyPrecool.Plan(Full, 30, 40, 10, 100, 110, 130, 20),
                Is.EqualTo((Outcome.Scheduled, (long?)0, (long?)110)));
        }

        [Test]
        public void Divisible()
        {
            Assert.That(DairyPrecool.Plan(Full, 70, 40, 10, 100, 90, 124, 20),
                Is.EqualTo((Outcome.Scheduled, (long?)3, (long?)103)));
        }

        [Test]
        public void Wide()
        {
            Assert.That(DairyPrecool.Plan(Full, int.MaxValue, int.MinValue, 1, 100, 90, long.MaxValue, 20),
                Is.EqualTo((Outcome.Scheduled, (long?)4294967295L, (long?)4294967395L)));
        }

        [Test]
        public void Overflow()
        {
            Assert.That(DairyPrecool.Plan(Full, 71, 40, 10, long.MaxValue - 2, 90, long.MaxValue, 1),
                Is.EqualTo((Outcome.NoWindow, (long?)4, (long?)null)));
        }
    }
}
