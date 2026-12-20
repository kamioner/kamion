using System;
using Game.Gameplay;
using NUnit.Framework;
using Band = Game.Gameplay.TableTennisSurrounds.Band;
using Outcome = Game.Gameplay.TableTennisSurrounds.Outcome;
using Surrounds = Game.Gameplay.TableTennisSurrounds;
using Table = Game.Gameplay.TableTennisSurrounds.Table;

namespace Game.Tests.EditMode
{
    // B-9704: fictional tournament table sizes and band lengths in mm (WORKING_VALUE).
    public sealed class B9704Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Table[] TypicalTables() => new[]
        {
            new Table("club", 2740, 1525),
            new Table("youth", 1600, 900),
            new Table("wide", 2740, 1700),
            new Table("mini", 1800, 1000),
            new Table("junior", 2200, 1200)
        };

        private static Band[] TypicalBands() => new[]
        {
            new Band("vault", 9000),
            new Band("slim", 5700),
            new Band("spare", 10000),
            new Band("tour", 8600),
            new Band("hall", 9200),
            new Band("club", 7000)
        };

        [Test]
        public void TypicalSmallestPerimeterFirstUsesShortestSufficientBand()
        {
            var result = Surrounds.Assign(Pallets, TypicalTables(), TypicalBands());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNotNull(result.Output);
            Assert.AreEqual(5, result.Output.Pairs.Count);
            Assert.AreEqual(0, result.Output.MissingTableIds.Count);
            CollectionAssert.AreEqual(new[] { "spare" }, result.Output.UnusedBandIds);

            AssertPair(result.Output.Pairs[0], "youth", "slim", 5000, 5700, 700);
            AssertPair(result.Output.Pairs[1], "mini", "club", 5600, 7000, 1400);
            AssertPair(result.Output.Pairs[2], "junior", "tour", 6800, 8600, 1800);
            AssertPair(result.Output.Pairs[3], "club", "vault", 8530, 9000, 470);
            AssertPair(result.Output.Pairs[4], "wide", "hall", 8880, 9200, 320);
        }

        [Test]
        public void WiderTableKeepsTheOnlyLongerBand()
        {
            var result = Surrounds.Assign(Pallets,
                new[] { new Table("wide", 2000, 1400), new Table("narrow", 2000, 1000) },
                new[] { new Band("long", 7000), new Band("short", 6100) });
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(2, result.Output.Pairs.Count);
            AssertPair(result.Output.Pairs[0], "narrow", "short", 6000, 6100, 100);
            AssertPair(result.Output.Pairs[1], "wide", "long", 6800, 7000, 200);
            Assert.AreEqual(0, result.Output.MissingTableIds.Count);
            Assert.AreEqual(0, result.Output.UnusedBandIds.Count);
        }

        [Test]
        public void EqualLengthFitsAndOrdinalTiesKeepAssignmentOrder()
        {
            var exact = Surrounds.Assign(Pallets,
                new[] { new Table("edge", 2000, 1000) },
                new[] { new Band("loose", 6500), new Band("exact", 6000) });
            Assert.AreEqual(Outcome.Complete, exact.Status);
            AssertPair(exact.Output.Pairs[0], "edge", "exact", 6000, 6000, 0);
            CollectionAssert.AreEqual(new[] { "loose" }, exact.Output.UnusedBandIds);

            var ties = Surrounds.Assign(Pallets,
                new[] { new Table("a", 2000, 1000), new Table("Z", 2000, 1000) },
                new[] { new Band("p2", 6000), new Band("p10", 6000) });
            Assert.AreEqual(Outcome.Complete, ties.Status);
            AssertPair(ties.Output.Pairs[0], "Z", "p10", 6000, 6000, 0);
            AssertPair(ties.Output.Pairs[1], "a", "p2", 6000, 6000, 0);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = Surrounds.Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownBits = Surrounds.Assign((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(Outcome.FitBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);

            var incompatibleNone = Surrounds.Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleRefrig = Surrounds.Assign(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRefrig.Status);
            Assert.IsNull(incompatibleRefrig.Output);

            var compatibleExtra = Surrounds.Assign(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Table>(),
                Array.Empty<Band>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Complete, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(0, compatibleExtra.Output.Pairs.Count);
        }

        [Test]
        public void InvalidDataIsDistinctFromInfeasibleShortage()
        {
            var table = new Table("ok", 2000, 1000);
            var band = new Band("box", 7000);
            var emptyTables = Array.Empty<Table>();
            var emptyBands = Array.Empty<Band>();

            Assert.AreEqual(Outcome.InvalidData, Surrounds.Assign(Pallets, null, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData, Surrounds.Assign(Pallets, emptyTables, null).Status);
            Assert.IsNull(Surrounds.Assign(Pallets, null, emptyBands).Output);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { table, table }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, emptyTables, new[] { band, band }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { new Table(" ", 2000, 1000) }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { new Table(" ok", 2000, 1000) }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, emptyTables, new[] { new Band(null, 7000) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { new Table("ok", 0, 1000) }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { new Table("ok", 2000, -1) }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, emptyTables, new[] { new Band("box", 0) }).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { default(Table) }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets, new[] { new Table("over", long.MaxValue, 1) }, emptyBands).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Surrounds.Assign(Pallets,
                    new[] { new Table("half", long.MaxValue / 2L, 1) }, emptyBands).Status);

            var missing = Surrounds.Assign(Pallets,
                new[] { new Table("over", 3000, 2000) }, new[] { band });
            Assert.AreEqual(Outcome.Infeasible, missing.Status);
            Assert.AreEqual(0, missing.Output.Pairs.Count);
            CollectionAssert.AreEqual(new[] { "over" }, missing.Output.MissingTableIds);
            CollectionAssert.AreEqual(new[] { "box" }, missing.Output.UnusedBandIds);

            var partial = Surrounds.Assign(Pallets, TypicalTables(),
                new[] { new Band("slim", 5700), new Band("club", 7000), new Band("tour", 8600), new Band("vault", 9000) });
            Assert.AreEqual(Outcome.Infeasible, partial.Status);
            Assert.AreEqual(4, partial.Output.Pairs.Count);
            CollectionAssert.AreEqual(new[] { "wide" }, partial.Output.MissingTableIds);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var tables = TypicalTables();
            var bands = TypicalBands();
            var originalTables = (Table[])tables.Clone();
            var originalBands = (Band[])bands.Clone();
            var first = Surrounds.Assign(Pallets, tables, bands);
            var second = Surrounds.Assign(Pallets, tables, bands);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.Pairs.Count, second.Output.Pairs.Count);
            for (int i = 0; i < first.Output.Pairs.Count; i++)
            {
                Assert.AreEqual(first.Output.Pairs[i].TableId, second.Output.Pairs[i].TableId);
                Assert.AreEqual(first.Output.Pairs[i].BandId, second.Output.Pairs[i].BandId);
                Assert.AreEqual(first.Output.Pairs[i].SurplusMm, second.Output.Pairs[i].SurplusMm);
            }
            CollectionAssert.AreEqual(first.Output.MissingTableIds, second.Output.MissingTableIds);
            CollectionAssert.AreEqual(first.Output.UnusedBandIds, second.Output.UnusedBandIds);
            CollectionAssert.AreEqual(originalTables, tables);
            CollectionAssert.AreEqual(originalBands, bands);

            long maxHalf = long.MaxValue / 2L;
            var max = Surrounds.Assign(Pallets,
                new[] { new Table("max", maxHalf - 1L, 1), new Table("one", 1, 1) },
                new[] { new Band("cap", long.MaxValue), new Band("tiny", 4) });
            Assert.AreEqual(Outcome.Complete, max.Status);
            AssertPair(max.Output.Pairs[0], "one", "tiny", 4, 4, 0);
            Assert.AreEqual("max", max.Output.Pairs[1].TableId);
            Assert.AreEqual("cap", max.Output.Pairs[1].BandId);
            Assert.AreEqual(long.MaxValue - 1L, max.Output.Pairs[1].PerimeterMm);
            Assert.AreEqual(1L, max.Output.Pairs[1].SurplusMm);
        }

        private static void AssertPair(
            Surrounds.Pair pair,
            string tableId,
            string bandId,
            long perimeterMm,
            long bandLengthMm,
            long surplusMm)
        {
            Assert.AreEqual(tableId, pair.TableId);
            Assert.AreEqual(bandId, pair.BandId);
            Assert.AreEqual(perimeterMm, pair.PerimeterMm);
            Assert.AreEqual(bandLengthMm, pair.BandLengthMm);
            Assert.AreEqual(surplusMm, pair.SurplusMm);
        }
    }
}
