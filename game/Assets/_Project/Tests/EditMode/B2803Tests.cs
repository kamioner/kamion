using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Tray = Game.Gameplay.NurseryCells.Tray;
using Outcome = Game.Gameplay.NurseryCells.Outcome;

// WORKING_VALUE
namespace Game.Tests.EditMode
{
    public class B2803Tests
    {
        [Test]
        public void UnknownDeclaration()
        {
            var result = NurseryCells.Count(null, -1, null);
            Assert.That(result, Is.EqualTo((Outcome.Unknown, 0L, 0L)));
        }

        [Test]
        public void MissingPallets()
        {
            var result = NurseryCells.Count(Feature.None, -1, null);
            Assert.That(result, Is.EqualTo((Outcome.Incompatible, 0L, 0L)));
        }

        [Test]
        public void Order3()
        {
            var result = NurseryCells.Count(Feature.Pallets, 3, new[] { new Tray(4, new[] { 0, 2, 3 }, new[] { 2 }), new Tray(2, new[] { 0 }, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.Fulfilled, 3L, 0L)));
        }

        [Test]
        public void Order5()
        {
            var result = NurseryCells.Count(Feature.Pallets, 5, new[] { new Tray(4, new[] { 0, 2, 3 }, new[] { 2 }), new Tray(2, new[] { 0 }, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, 3L, 2L)));
        }

        [Test]
        public void Order2()
        {
            var result = NurseryCells.Count(Feature.Pallets, 2, new[] { new Tray(4, new[] { 0, 2, 3 }, new[] { 2 }), new Tray(2, new[] { 0 }, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.Fulfilled, 3L, 0L)));
        }

        [Test]
        public void MaxOrder()
        {
            var result = NurseryCells.Count(Feature.Pallets, long.MaxValue, new Tray[0]);
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, 0L, long.MaxValue)));
        }

        [Test]
        public void NegativeOrder()
        {
            var result = NurseryCells.Count(Feature.Pallets, -1, new Tray[0]);
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void NullTrays()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, null);
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void EmptyLoss()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, new[] { 0 }, new[] { 1 }) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void DuplicateCell()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, new[] { 0, 0 }, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void DuplicateLoss()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, new[] { 0 }, new[] { 0, 0 }) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void UpperBound()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, new[] { 2 }, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void NegativeCell()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, new[] { -1 }, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void ZeroCapacity()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(0, new int[0], new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void MissingOccupied()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, null, new int[0]) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }

        [Test]
        public void MissingLosses()
        {
            var result = NurseryCells.Count(Feature.Pallets, 1, new[] { new Tray(1, new[] { 0 }, new int[0]), new Tray(2, new int[0], null) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, 0L, 0L)));
        }
    }
}
