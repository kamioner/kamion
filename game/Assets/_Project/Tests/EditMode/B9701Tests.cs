using Game.Gameplay;
using NUnit.Framework;
using Kit = Game.Gameplay.TableTennisTableKits.Kit;
using Net = Game.Gameplay.TableTennisTableKits.Net;
using Size = Game.Gameplay.TableTennisTableKits.Size;
using Status = Game.Gameplay.TableTennisTableKits.Status;
using Table = Game.Gameplay.TableTennisTableKits.Table;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie table-tennis stock (WORKING_VALUE). Lengths in mm.
    public sealed class B9701Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Size[] TypicalSizes() => new[]
        {
            new Size("reg", 2740, 3),
            new Size("mini", 1520, 2)
        };

        private static Table[] TypicalTables() => new[]
        {
            new Table("T-r3", "reg", true),
            new Table("T-m2", "mini", true),
            new Table("T-r1", "reg", true),
            new Table("T-r4", "reg", false),
            new Table("T-m1", "mini", true),
            new Table("T-r2", "reg", true)
        };

        private static Net[] TypicalNets() => new[]
        {
            new Net("N-r4", "reg", true),
            new Net("N-m2", "mini", true),
            new Net("N-r1", "reg", true),
            new Net("N-mX", "mini", false),
            new Net("N-r3", "reg", true),
            new Net("N-m1", "mini", true),
            new Net("N-r2", "reg", true)
        };

        [Test]
        public void TypicalStockFormsSameSizeKitsAndLeavesSpareNet()
        {
            var result = TableTennisTableKits.Evaluate(
                Pallets, TypicalSizes(), TypicalTables(), TypicalNets());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasInventory);
            Assert.AreEqual(5L, result.TotalKits);
            Assert.AreEqual(0L, result.TotalMissingKits);
            Assert.AreEqual(2, result.BySize.Count);

            Assert.AreEqual("mini", result.BySize[0].SizeId);
            Assert.AreEqual(1520, result.BySize[0].LengthMm);
            Assert.AreEqual(2L, result.BySize[0].ServiceableTables);
            Assert.AreEqual(2L, result.BySize[0].ServiceableNets);
            Assert.AreEqual(2L, result.BySize[0].Kits);
            Assert.AreEqual(0L, result.BySize[0].LooseTables);
            Assert.AreEqual(0L, result.BySize[0].LooseNets);
            Assert.AreEqual(0L, result.BySize[0].MissingKits);

            Assert.AreEqual("reg", result.BySize[1].SizeId);
            Assert.AreEqual(2740, result.BySize[1].LengthMm);
            Assert.AreEqual(3L, result.BySize[1].ServiceableTables);
            Assert.AreEqual(4L, result.BySize[1].ServiceableNets);
            Assert.AreEqual(3L, result.BySize[1].Kits);
            Assert.AreEqual(0L, result.BySize[1].LooseTables);
            Assert.AreEqual(1L, result.BySize[1].LooseNets);
            CollectionAssert.AreEqual(new[] { "N-r4" }, result.BySize[1].LooseNetIds);

            CollectionAssert.AreEqual(
                new[]
                {
                    new Kit("mini", "T-m1", "N-m1"),
                    new Kit("mini", "T-m2", "N-m2"),
                    new Kit("reg", "T-r1", "N-r1"),
                    new Kit("reg", "T-r2", "N-r2"),
                    new Kit("reg", "T-r3", "N-r3")
                },
                result.Kits);
            CollectionAssert.AreEqual(new[] { "N-r4" }, result.LooseNetIds);
            Assert.AreEqual(0, result.LooseTableIds.Count);
        }

        [Test]
        public void OneTableStaysWithoutNetOfTheSameSize()
        {
            var sizes = new[] { new Size("reg", 2740, 2), new Size("mini", 1520, 0) };
            var tables = new[]
            {
                new Table("T-r1", "reg", true),
                new Table("T-r2", "reg", true),
                new Table("T-r3", "reg", true)
            };
            var nets = new[]
            {
                new Net("N-r2", "reg", true),
                new Net("N-r1", "reg", true),
                new Net("N-m9", "mini", true)
            };

            var result = TableTennisTableKits.Evaluate(Pallets, sizes, tables, nets);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(2L, result.TotalKits);
            Assert.AreEqual("mini", result.BySize[0].SizeId);
            Assert.AreEqual(0L, result.BySize[0].Kits);
            CollectionAssert.AreEqual(new[] { "N-m9" }, result.BySize[0].LooseNetIds);
            Assert.AreEqual("reg", result.BySize[1].SizeId);
            Assert.AreEqual(3L, result.BySize[1].ServiceableTables);
            Assert.AreEqual(2L, result.BySize[1].ServiceableNets);
            Assert.AreEqual(2L, result.BySize[1].Kits);
            Assert.AreEqual(1L, result.BySize[1].LooseTables);
            CollectionAssert.AreEqual(new[] { "T-r3" }, result.BySize[1].LooseTableIds);
            CollectionAssert.AreEqual(
                new[]
                {
                    new Kit("reg", "T-r1", "N-r1"),
                    new Kit("reg", "T-r2", "N-r2")
                },
                result.Kits);
            CollectionAssert.AreEqual(new[] { "T-r3" }, result.LooseTableIds);
            CollectionAssert.AreEqual(new[] { "N-m9" }, result.LooseNetIds);
        }

        [Test]
        public void SpareNetOfAnotherSizeDoesNotFillShortage()
        {
            var sizes = new[] { new Size("mini", 1520, 1), new Size("reg", 2740, 0) };
            var tables = new[] { new Table("T-a", "mini", true) };
            var nets = new[] { new Net("N-b", "reg", true) };

            var result = TableTennisTableKits.Evaluate(Pallets, sizes, tables, nets);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(0L, result.TotalKits);
            Assert.AreEqual(1L, result.TotalMissingKits);
            Assert.AreEqual(0, result.Kits.Count);
            Assert.AreEqual(1L, result.BySize[0].MissingKits);
            Assert.AreEqual(1L, result.BySize[0].MissingNets);
            CollectionAssert.AreEqual(new[] { "T-a" }, result.LooseTableIds);
            CollectionAssert.AreEqual(new[] { "N-b" }, result.LooseNetIds);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesAndRanges()
        {
            var sizes = TypicalSizes();
            var tables = TypicalTables();
            var nets = TypicalNets();

            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets, null, tables, nets).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets, sizes, null, nets).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets, sizes, tables, null).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets,
                    new[] { new Size(" ", 2740, 1) }, tables, nets).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets,
                    new[] { new Size("reg", 0, 1) },
                    new[] { new Table("T-r1", "reg", true) },
                    new[] { new Net("N-r1", "reg", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets,
                    new[] { new Size("reg", 2740, -1) },
                    new[] { new Table("T-r1", "reg", true) },
                    new[] { new Net("N-r1", "reg", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets,
                    new[] { new Size("reg", 2740, 1), new Size("reg", 2740, 1) },
                    tables, nets).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets, sizes,
                    new[] { new Table("T-r1", "reg", true), new Table("T-r1", "mini", true) },
                    nets).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets, sizes, tables,
                    new[] { new Net("N-r1", "ghost", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets, sizes,
                    new[] { new Table(" T-r1", "reg", true) }, nets).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisTableKits.Evaluate(Pallets,
                    new[]
                    {
                        new Size("a", 1000, long.MaxValue),
                        new Size("b", 1000, long.MaxValue)
                    },
                    new Table[0], new Net[0]).State);
            Assert.IsFalse(TableTennisTableKits.Evaluate(Pallets, null, tables, nets).HasInventory);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = TableTennisTableKits.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasInventory);
            Assert.AreEqual(0, unknown.Kits.Count);

            var unknownBits = TableTennisTableKits.Evaluate((CargoFit.Feature)8, TypicalSizes(),
                TypicalTables(), TypicalNets());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasInventory);

            var rejected = TableTennisTableKits.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.AreEqual(Status.Incompatible, rejected.State);
            Assert.IsFalse(rejected.HasInventory);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, rejected.MissingFeatures);

            var extra = TableTennisTableKits.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                TypicalSizes(), TypicalTables(), TypicalNets());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Verdict);
            Assert.AreEqual(Status.Complete, extra.State);
            Assert.AreEqual(5L, extra.TotalKits);
        }

        [Test]
        public void RepeatsWithoutChangingInput()
        {
            var sizes = TypicalSizes();
            var tables = TypicalTables();
            var nets = TypicalNets();
            var originalSizes = (Size[])sizes.Clone();
            var originalTables = (Table[])tables.Clone();
            var originalNets = (Net[])nets.Clone();

            var first = TableTennisTableKits.Evaluate(Pallets, sizes, tables, nets);
            var second = TableTennisTableKits.Evaluate(Pallets, sizes, tables, nets);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalKits, second.TotalKits);
            CollectionAssert.AreEqual(first.Kits, second.Kits);
            CollectionAssert.AreEqual(first.LooseNetIds, second.LooseNetIds);
            CollectionAssert.AreEqual(originalSizes, sizes);
            CollectionAssert.AreEqual(originalTables, tables);
            CollectionAssert.AreEqual(originalNets, nets);
        }

        [Test]
        public void DamagedPiecesAreIgnoredAndEmptyCatalogIsComplete()
        {
            var sizes = new[] { new Size("reg", 2740, 1) };
            var tables = new[]
            {
                new Table("T-ok", "reg", true),
                new Table("T-bad", "reg", false)
            };
            var nets = new[]
            {
                new Net("N-ok", "reg", true),
                new Net("N-bad", "reg", false)
            };

            var ready = TableTennisTableKits.Evaluate(Pallets, sizes, tables, nets);
            Assert.AreEqual(Status.Complete, ready.State);
            Assert.AreEqual(1L, ready.TotalKits);
            CollectionAssert.AreEqual(new[] { new Kit("reg", "T-ok", "N-ok") }, ready.Kits);
            Assert.AreEqual(0, ready.LooseTableIds.Count);
            Assert.AreEqual(0, ready.LooseNetIds.Count);

            var empty = TableTennisTableKits.Evaluate(
                Pallets, new Size[0], new Table[0], new Net[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.AreEqual(0L, empty.TotalKits);
            Assert.AreEqual(0, empty.BySize.Count);
        }
    }
}
