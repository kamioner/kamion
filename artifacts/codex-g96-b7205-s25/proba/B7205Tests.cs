using System;
using Game.Gameplay;
using NUnit.Framework;
using Stock = Game.Gameplay.VeloPartsChains.Stock;
using static Game.Gameplay.VeloPartsChains;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample stock and model data.
    public class B7205Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(20, 10, 8, 3)]
        [TestCase(20, 10, 2, 2)]
        [TestCase(9, 9, 5, 0)]
        [TestCase(19, 19, 5, 2)]
        [TestCase(10, 0, 0, 0)]
        [TestCase(10, 0, 1, 1)]
        public void CountsWholeCuts(int first, int second, int clips, int expected)
        {
            var rolls = new[] { new Stock("z", "X", first), new Stock("a", "X", second),
                new Stock("b", "x", 100) };
            var lots = new[] { new Stock("c", "X", clips), new Stock("d", "x", 100) };
            var result = Calculate(Pallets, "X", 11, rolls, lots);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Kits, Is.EqualTo((long)expected));
            Assert.That(Calculate(Pallets, "X", 11, rolls, lots), Is.EqualTo(result));
            Assert.That(rolls[0].Id, Is.EqualTo("z"));
            Assert.That(lots[0].Count, Is.EqualTo(clips));
        }

        [Test]
        public void EmptyStockIsValid()
        {
            Assert.That(Calculate(Pallets, "X", 2, Array.Empty<Stock>(), Array.Empty<Stock>()).Kits,
                Is.EqualTo(0L));
        }

        [Test]
        public void SumsBeyondIntRange()
        {
            var items = new[] { new Stock("A", "X", int.MaxValue), new Stock("a", "X", int.MaxValue) };
            Assert.That(Calculate(Pallets, "X", 2, items, items).Kits, Is.EqualTo(2L * int.MaxValue));
        }

        [Test]
        public void CargoTakesPrecedence()
        {
            var unknown = Calculate(null, null, 0, null, null);
            var rejected = Calculate(CargoFit.Feature.None, null, 0, null, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Kits, Is.Null);
            Assert.That(rejected.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(rejected.Kits, Is.Null);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenWhenNoKitsArePossible()
        {
            var empty = Array.Empty<Stock>();
            var duplicate = new[] { new Stock("a", "X", 1), new Stock("a", "Y", 2) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, "X", 2, null, empty));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, "X", 2, empty, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, " ", 2, empty, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, "X", 1, empty, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, "X", 2, duplicate, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, "X", 2, empty, duplicate));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, "X", 2, new Stock[1], empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, "X", 2, empty,
                new[] { new Stock("a", " X", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, "X", 2,
                new[] { new Stock("a", "Y", -1) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, "X", 2, empty,
                new[] { new Stock("a", "X", -1) }));
        }
    }
}
