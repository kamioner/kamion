using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetRooms;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions, pack sizes, stock and reserves.
    public class B4901Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Pattern Oak = new Pattern("oak", 1000000, 0);
        static readonly Zone Half = new Zone("left", "oak", 500, 1000);

        [Test]
        public void GroupsBeforeRoundingAndPreservesInputs()
        {
            var patterns = new[] { Oak, new Pattern("Oak", 1100000, 100, 1), new Pattern("unused", 1, 0) };
            var zones = new[] { Half, new Zone("middle", "Oak", 1000, 1000),
                new Zone("right", "oak", 500, 1000) };
            var originalPatterns = (Pattern[])patterns.Clone();
            var originalZones = (Zone[])zones.Clone();
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, patterns, zones);
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual(2, result.Orders.Count);
            var first = result.Orders[0];
            Assert.AreEqual("Oak", first.PatternId);
            Assert.AreEqual(1000000L, first.AreaMm2);
            Assert.AreEqual(1L, first.Packs);
            Assert.AreEqual(100000L, first.SurplusMm2);
            var second = result.Orders[1];
            Assert.AreEqual("oak", second.PatternId);
            Assert.AreEqual(1000000L, second.AreaMm2);
            Assert.AreEqual(1L, second.Packs);
            Assert.AreEqual(0L, second.SurplusMm2);
            CollectionAssert.AreEqual(result.Orders, Plan(Pallets, patterns, zones).Orders);
            CollectionAssert.AreEqual(originalPatterns, patterns);
            CollectionAssert.AreEqual(originalZones, zones);
        }

        [TestCase(500, 500, 1001, 1, 1)]
        [TestCase(500, 501, 1001, 2, 1001)]
        [TestCase(1, 1, 2, 2, 2)]
        public void FractionalReserveIsAppliedOnce(int a, int b, int pack, int count, int surplus)
        {
            var result = Plan(Pallets, new[] { new Pattern("x", pack, 1) },
                new[] { new Zone("a", "x", a, 1), new Zone("b", "x", b, 1) });
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual(count, result.Orders[0].Packs);
            Assert.AreEqual(surplus, result.Orders[0].SurplusMm2);
        }

        [Test]
        public void FitsLongEvenWhenScaledNumeratorExceedsLong()
        {
            var result = Plan(Pallets, new[] { new Pattern("x", long.MaxValue, 0) },
                new[] { new Zone("a", "x", long.MaxValue, 1) });
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual(1L, result.Orders[0].Packs);
            Assert.AreEqual(0L, result.Orders[0].SurplusMm2);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            Reject(Status.Unknown, null, null, null);
            Reject(Status.Unknown, null, null, (CargoFit.Feature)9);
            Reject(Status.Incompatible, null, null, CargoFit.Feature.None);
            Reject(Status.Incompatible, null, null, CargoFit.Feature.LooseBulk);
        }

        [Test]
        public void NoPartialOrderWhenOnePatternIsShort()
        {
            Reject(Status.InsufficientStock, new[] { Oak, new Pattern("x", 10, 1, 1) },
                new[] { Half, new Zone("b", "x", 2, 5) });
        }

        [Test]
        public void RejectsIncompleteOrAmbiguousDefinitions()
        {
            var patterns = new[] { Oak };
            var zones = new[] { Half };
            Reject(Status.InvalidData, null, zones);
            Reject(Status.InvalidData, patterns, null);
            Reject(Status.InvalidData, patterns, new Zone[0]);
            Reject(Status.InvalidData, new[] { Oak, Oak }, zones);
            Reject(Status.InvalidData, patterns, new[] { Half, Half });
            Reject(Status.InvalidData, new[] { Oak, new Pattern(" ", 1, 0) }, zones);
            Reject(Status.InvalidData, patterns, new[] { new Zone(null, "oak", 1, 1) });
            Reject(Status.InvalidData, patterns, new[] { new Zone("a", null, 1, 1) });
            Reject(Status.InvalidData, patterns, new[] { new Zone("a", "Oak", 1, 1) });
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            var zones = new[] { Half };
            Reject(Status.InvalidData, new[] { new Pattern("oak", 0, 0) }, zones);
            Reject(Status.InvalidData, new[] { new Pattern("oak", 1, -1) }, zones);
            Reject(Status.InvalidData, new[] { new Pattern("oak", 1, 0, -1) }, zones);
            Reject(Status.InvalidData, new[] { Oak }, new[] { new Zone("a", "oak", 0, 1) });
            Reject(Status.InvalidData, new[] { Oak }, new[] { new Zone("a", "oak", 1, -1) });
        }

        [Test]
        public void RejectsOverflowInRectangleSumPackCountOrCoverage()
        {
            var max = new Zone("a", "oak", long.MaxValue, 1);
            Reject(Status.InvalidData, new[] { Oak }, new[] { new Zone("a", "oak", long.MaxValue, 2) });
            Reject(Status.InvalidData, new[] { Oak }, new[] { max, Half });
            Reject(Status.InvalidData, new[] { new Pattern("oak", 1, 1) }, new[] { max });
            Reject(Status.InvalidData, new[] { new Pattern("oak", 2, 0) }, new[] { max });
        }

        static void Reject(Status expected, Pattern[] patterns, Zone[] zones, CargoFit.Feature? declared = Pallets)
        {
            var result = Plan(declared, patterns, zones);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Orders.Count);
        }
    }
}
