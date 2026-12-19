using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsBrakes;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: wszystkie dane przykładowe.
    public class B7206Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Model Mixed = new Model("M", "A", "B");
        private static readonly Model Same = new Model("S", "A", "A");

        [Test]
        public void PreservesQueueAndInputsAcrossRuns()
        {
            var models = new[] { Same, Mixed };
            var stock = new[] { new Stock("a", 9), new Stock("B", 1), new Stock("A", 3) };
            var repairs = new[] { new Repair("z", "M"), new Repair("b", "M"), new Repair("a", "S") };
            var first = Reserve(Pallets | CargoFit.Feature.LooseBulk, models, stock, repairs);
            var second = Reserve(Pallets, models, stock, repairs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            CollectionAssert.AreEqual(new[] { "z", "a" }, first.Result.ServedIds);
            CollectionAssert.AreEqual(new[] { "A", "B", "a" }, first.Result.Remaining.Keys);
            CollectionAssert.AreEqual(new long[] { 0, 0, 9 }, first.Result.Remaining.Values);
            CollectionAssert.AreEqual(first.Result.ServedIds, second.Result.ServedIds);
            CollectionAssert.AreEqual(first.Result.Remaining, second.Result.Remaining);
            CollectionAssert.AreEqual(new[] { Same, Mixed }, models);
            CollectionAssert.AreEqual(new[] { new Stock("a", 9), new Stock("B", 1), new Stock("A", 3) }, stock);
            CollectionAssert.AreEqual(new[] { new Repair("z", "M"), new Repair("b", "M"), new Repair("a", "S") }, repairs);
        }

        [Test]
        public void OnePairCannotCoverBothAxles()
        {
            var result = Reserve(Pallets, new[] { Same }, new[] { new Stock("A", 1) },
                new[] { new Repair("r", "S") }).Result;
            Assert.AreEqual(0, result.ServedIds.Count);
            Assert.AreEqual(1L, result.Remaining["A"]);
        }

        [Test]
        public void MissingFrontAndEmptyRearLeaveOtherAxleUntouched()
        {
            var result = Reserve(Pallets, new[] { Mixed, new Model("N", "C", "A") },
                new[] { new Stock("A", 1), new Stock("B", 0) },
                new[] { new Repair("1", "N"), new Repair("2", "M") }).Result;
            Assert.AreEqual(0, result.ServedIds.Count);
            CollectionAssert.AreEqual(new long[] { 1, 0 }, result.Remaining.Values);
        }

        [Test]
        public void MaximumStockNeedsNoAddition()
        {
            var result = Reserve(Pallets, new[] { Same }, new[] { new Stock("A", long.MaxValue) },
                new[] { new Repair("r", "S") }).Result;
            Assert.AreEqual(long.MaxValue - 2, result.Remaining["A"]);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Reserve(null, null, null, null);
            var invalid = Reserve((CargoFit.Feature)128, null, null, null);
            var blocked = Reserve(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsDuplicateDefinitionsAndEvents()
        {
            var models = new[] { Same };
            var stock = new[] { new Stock("A", 2) };
            var repairs = new[] { new Repair("r", "S") };
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, new[] { Same, Same }, stock, repairs));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, models, new[] { stock[0], stock[0] }, repairs));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, models, stock, new[] { repairs[0], repairs[0] }));
            Assert.AreEqual(2L, stock[0].Pairs);
        }

        [Test]
        public void RejectsInvalidDataEvenWithoutStock()
        {
            var models = new[] { Mixed };
            var stock = Array.Empty<Stock>();
            var repairs = Array.Empty<Repair>();
            Assert.Throws<ArgumentNullException>(() => Reserve(Pallets, null, stock, repairs));
            Assert.Throws<ArgumentNullException>(() => Reserve(Pallets, models, null, repairs));
            Assert.Throws<ArgumentNullException>(() => Reserve(Pallets, models, stock, null));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, new[] { default(Model) }, stock, repairs));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, new[] { new Model("M", " ", "B") }, stock, repairs));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, new[] { new Model("M", "A", null) }, stock, repairs));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, models, new[] { new Stock(" A", 1) }, repairs));
            Assert.Throws<ArgumentOutOfRangeException>(() => Reserve(Pallets, models, new[] { new Stock("A", long.MinValue) }, repairs));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, models, stock, new[] { new Repair("", "M") }));
            Assert.Throws<ArgumentException>(() => Reserve(Pallets, models, stock, new[] { new Repair("r", "m") }));
        }
    }
}
