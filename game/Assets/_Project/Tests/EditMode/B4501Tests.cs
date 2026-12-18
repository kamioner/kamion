using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraParts;

namespace Game.Tests
{
    // All scenario data are WORKING_VALUE.
    public class B4501Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void BlockedBeforeReadingLists(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void SurplusCannotCrossEitherDimension()
        {
            var parts = new[] { new Part("b", "X", 2), new Part("A", "y", 1), new Part("A", "X", 1) };
            var stock = new[] { new Instrument("i", "A", "X"), new Instrument("I", "A", "X"),
                new Instrument("j", "b", "X") };
            var before = (Part[])parts.Clone();
            var items = (Instrument[])stock.Clone();
            var result = Check(Pallets, parts, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsFalse(result.Plan.CanDepart);
            CollectionAssert.AreEqual(new[] { new Part("A", "y", 1), new Part("b", "X", 1) },
                result.Plan.Missing);
            CollectionAssert.AreEqual(before, parts);
            CollectionAssert.AreEqual(items, stock);
        }

        [Test]
        public void EnoughWorkingUnits()
        {
            var result = Check(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Part("A", "X", 2) },
                new[] { new Instrument("1", "A", "X"), new Instrument("2", "A", "X") });
            Assert.IsTrue(result.Plan.CanDepart);
            Assert.IsEmpty(result.Plan.Missing);
        }

        [Test]
        public void EmptyStockAndTotalBeyondIntMax()
        {
            var plan = Check(Pallets, new[] { new Part("A", "a", int.MaxValue),
                new Part("A", "Z", int.MaxValue) }, Array.Empty<Instrument>()).Plan;
            CollectionAssert.AreEqual(new[] { new Part("A", "Z", int.MaxValue),
                new Part("A", "a", int.MaxValue) }, plan.Missing);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void InvalidQuantity(int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Check(Pallets, new[] { new Part("A", "X", count) }, Array.Empty<Instrument>()));
        }

        [Test]
        public void MissingListsOrRequirements()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, Array.Empty<Instrument>()));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, new[] { new Part("A", "X", 1) }, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Array.Empty<Part>(), Array.Empty<Instrument>()));
        }

        [Test]
        public void RejectDuplicatesEvenAfterDemandIsMet()
        {
            var part = new Part("A", "X", 1);
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { part, part }, Array.Empty<Instrument>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { part },
                new[] { new Instrument("i", "A", "X"), new Instrument("i", "B", "Y") }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void InvalidIds(string id)
        {
            var parts = new[] { new Part("A", "X", 1) };
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Part(id, "X", 1) }, Array.Empty<Instrument>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Part("A", id, 1) }, Array.Empty<Instrument>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, parts, new[] { new Instrument(id, "A", "X") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, parts, new[] { new Instrument("i", id, "X") }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, parts, new[] { new Instrument("i", "A", id) }));
        }
    }
}
