using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.RailSideJob;

// WORKING_VALUE: fictional simulation minutes and job IDs.
namespace Game.Tests.EditMode
{
    public class B2411Tests
    {
        [Test]
        public void LongReturn()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] { new Job("A", 10, 20, 60), new Job("B", 10, 40, 10) });
            Assert.That(result, Is.EqualTo((Outcome.Selected, (string)"B", (int?)40)));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Choose(100, 200, null, new Job[] { new Job("A", 10, 20, 60), new Job("B", 10, 40, 10) });
            Assert.That(result, Is.EqualTo((Outcome.Unknown, (string)null, (int?)null)));
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = Choose(100, 200, Feature.None, new Job[] { new Job("A", 10, 20, 60), new Job("B", 10, 40, 10) });
            Assert.That(result, Is.EqualTo((Outcome.Incompatible, (string)null, (int?)null)));
        }

        [Test]
        public void Exact()
        {
            var result = Choose(100, 160, Feature.Pallets, new Job[] { new Job("A", 10, 40, 10) });
            Assert.That(result, Is.EqualTo((Outcome.Selected, (string)"A", (int?)0)));
        }

        [Test]
        public void Late()
        {
            var result = Choose(100, 159, Feature.Pallets, new Job[] { new Job("A", 10, 40, 10) });
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, (string)null, (int?)null)));
        }

        [Test]
        public void Ordinal()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] { new Job("a", 0, 30, 0), new Job("Z", 5, 20, 5) });
            Assert.That(result, Is.EqualTo((Outcome.Selected, (string)"Z", (int?)70)));
        }

        [Test]
        public void Overflow()
        {
            var result = Choose(0, int.MaxValue, Feature.Pallets, new Job[] { new Job("X", int.MaxValue, int.MaxValue, 3) });
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, (string)null, (int?)null)));
        }

        [Test]
        public void Empty()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] {  });
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, (string)null, (int?)null)));
        }

        [Test]
        public void InvalidWindow()
        {
            var result = Choose(100, 100, Feature.Pallets, new Job[] { new Job("A", 10, 20, 60), new Job("B", 10, 40, 10) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, (int?)null)));
        }

        [Test]
        public void Duplicate()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] { new Job("A", 0, 1, 0), new Job("A", 0, 2, 0) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, (int?)null)));
        }

        [Test]
        public void NegativeReturn()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] { new Job("A", 0, 1, -1) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, (int?)null)));
        }

        [Test]
        public void ZeroCourse()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] { new Job("A", 1, 0, 2) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, (int?)null)));
        }

        [Test]
        public void BlankId()
        {
            var result = Choose(100, 200, Feature.Pallets, new Job[] { new Job(" ", 0, 1, 0) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, (int?)null)));
        }
    }
}
