using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.QuarryRemainder.Status;

// WORKING_VALUE: synthetic inputs in kg and simulation minutes.
namespace Game.Tests.EditMode
{
    public class B2515Tests
    {
        [Test]
        public void ExactDeadline()
        {
            var result = QuarryRemainder.Plan(25, 10, 60, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.Complete, 3L, 5L, 0L)));
        }

        [Test]
        public void OneMinuteLate()
        {
            var result = QuarryRemainder.Plan(25, 10, 61, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.NoSolution, 2L, 10L, 5L)));
        }

        [Test]
        public void NoTrip()
        {
            var result = QuarryRemainder.Plan(25, 10, 101, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.NoSolution, 0L, 0L, 25L)));
        }

        [Test]
        public void FullLoadsOnly()
        {
            var result = QuarryRemainder.Plan(20, 10, 60, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.Complete, 2L, 10L, 0L)));
        }

        [Test]
        public void AlreadyComplete()
        {
            var result = QuarryRemainder.Plan(0, 10, 60, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.Complete, 0L, 0L, 0L)));
        }

        [Test]
        public void MaxDeadline()
        {
            var result = QuarryRemainder.Plan(long.MaxValue, 1, 0, 1, long.MaxValue, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.Complete, long.MaxValue, 1L, 0L)));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = QuarryRemainder.Plan(25, 10, 60, 20, 100, null);
            Assert.That(result, Is.EqualTo((Status.Unknown, 0L, 0L, 0L)));
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = QuarryRemainder.Plan(25, 10, 60, 20, 100, Feature.None);
            Assert.That(result, Is.EqualTo((Status.Incompatible, 0L, 0L, 0L)));
        }

        [Test]
        public void InvalidMass()
        {
            var result = QuarryRemainder.Plan(-1, 10, 60, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.InvalidInput, 0L, 0L, 0L)));
        }

        [Test]
        public void InvalidCapacity()
        {
            var result = QuarryRemainder.Plan(25, 0, 60, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.InvalidInput, 0L, 0L, 0L)));
        }

        [Test]
        public void InvalidFirstMinute()
        {
            var result = QuarryRemainder.Plan(25, 10, -1, 20, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.InvalidInput, 0L, 0L, 0L)));
        }

        [Test]
        public void InvalidInterval()
        {
            var result = QuarryRemainder.Plan(25, 10, 60, 0, 100, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.InvalidInput, 0L, 0L, 0L)));
        }

        [Test]
        public void InvalidDeadline()
        {
            var result = QuarryRemainder.Plan(25, 10, 60, 20, -1, Feature.LooseBulk);
            Assert.That(result, Is.EqualTo((Status.InvalidInput, 0L, 0L, 0L)));
        }
    }
}
