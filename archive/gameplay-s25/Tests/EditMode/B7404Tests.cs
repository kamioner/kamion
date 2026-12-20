using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayShelfLoad;

namespace Game.Tests.EditMode
{
    public class B7404Tests
    {
        // WORKING_VALUE: all sample masses and limits in grams.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly Shelf[] shelves = { new Shelf("a", 50), new Shelf("Z", 100) };
        readonly Crate[] crates = {
            new Crate("x", "Z", 40), new Crate("y", "a", 50), new Crate("z", "Z", 60)
        };

        [Test]
        public void ExactLimitsAndOrdinalOrder()
        {
            var result = Check(Pallets | CargoFit.Feature.LooseBulk, 10, 160, shelves, crates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsTrue(result.Load.Fits);
            Assert.AreEqual(160L, result.Load.GrossG);
            Assert.AreEqual(2, result.Load.Shelves.Count);
            Assert.AreEqual("Z", result.Load.Shelves[0].Shelf.Id);
            Assert.AreEqual(100L, result.Load.Shelves[0].MassG);
            Assert.AreEqual(50L, result.Load.Shelves[1].MassG);
        }

        [Test]
        public void GrossOnly()
        {
            var load = Check(Pallets, 10, 159, shelves, crates).Load;
            Assert.IsFalse(load.Fits);
            Assert.AreEqual(1L, load.RackExcessG);
            Assert.AreEqual(0L, load.Shelves[0].ExcessG);
            Assert.AreEqual(0L, load.Shelves[1].ExcessG);
        }

        [Test]
        public void OneGramOverShelf()
        {
            var load = Check(Pallets, 0, 100, shelves, new[] { new Crate("x", "a", 51) }).Load;
            Assert.IsFalse(load.Fits);
            Assert.AreEqual(0L, load.RackExcessG);
            Assert.AreEqual(0L, load.Shelves[0].MassG);
            Assert.AreEqual(1L, load.Shelves[1].ExcessG);
        }

        [Test]
        public void SimultaneousOverloads()
        {
            var load = Check(Pallets, 10, 160, shelves,
                new[] { new Crate("x", "Z", 102), new Crate("X", "a", 51) }).Load;
            Assert.AreEqual(3L, load.RackExcessG);
            Assert.AreEqual(2L, load.Shelves[0].ExcessG);
            Assert.AreEqual(1L, load.Shelves[1].ExcessG);
        }

        [Test]
        public void EmptyRackStillCountsTare()
        {
            var load = Check(Pallets, 10, 9, shelves, Array.Empty<Crate>()).Load;
            Assert.AreEqual(10L, load.GrossG);
            Assert.AreEqual(1L, load.RackExcessG);
        }

        [Test]
        public void BlockedBeforeEnumeration()
        {
            var unknown = Check(null, 0, 160, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Load);
            var invalid = Check((CargoFit.Feature)128, 0, 160, shelves, crates);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Verdict);
            Assert.IsNull(invalid.Load);
            var blocked = Check(CargoFit.Feature.None, 0, 160, shelves, crates);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Load);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 0, 1, null, crates));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 0, 1, shelves, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, Array.Empty<Shelf>(), crates));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, new[] { shelves[0], shelves[0] }, crates));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, new[] { new Shelf(" ", 1) }, crates));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, new[] { new Shelf("a", 0) }, crates));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, -1, 1, shelves, crates));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, 0, shelves, crates));
        }

        [Test]
        public void InvalidCrates()
        {
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, shelves, new[] { crates[0], new Crate("x", "a", 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, shelves, new[] { new Crate(null, "a", 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, shelves, new[] { new Crate("x", "A", 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, shelves, new[] { new Crate("x", "a", 0) }));
        }

        [Test]
        public void OverflowIsInvalid()
        {
            Assert.Throws<OverflowException>(() => Check(Pallets, long.MaxValue, 1, shelves, crates));
            Assert.Throws<OverflowException>(() => Check(Pallets, 0, 1, shelves,
                new[] { new Crate("x", "a", long.MaxValue), new Crate("y", "a", 1) }));
        }

        [Test]
        public void RepeatWithoutMutatingInputs()
        {
            var before = (Crate[])crates.Clone();
            var definitions = (Shelf[])shelves.Clone();
            var first = Check(Pallets, 10, 159, shelves, crates).Load;
            var second = Check(Pallets, 10, 159, shelves, crates).Load;
            CollectionAssert.AreEqual(before, crates);
            CollectionAssert.AreEqual(definitions, shelves);
            CollectionAssert.AreEqual(first.Shelves, second.Shelves);
            Assert.AreEqual(first.GrossG, second.GrossG);
            Assert.AreEqual(first.RackExcessG, second.RackExcessG);
        }
    }
}
