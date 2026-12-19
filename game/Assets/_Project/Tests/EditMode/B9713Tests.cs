using System;
using Game.Gameplay;
using NUnit.Framework;
using ReturnItem = Game.Gameplay.TableTennisRepairBatch.ReturnItem;

namespace Game.Tests.EditMode
{
    // Fictional tournament racket return data (WORKING_VALUE).
    public sealed class B9713Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Workshops = { "WS-B", "WS-A", "WS-UNUSED" };
        private static readonly string[] FaultTypes = { "rubber", "handle", "edge" };

        [Test]
        public void TypicalGroupingProducesFullBatchesAndRemaindersInOrder()
        {
            var returns = new[]
            {
                new ReturnItem("r5", "WS-A", "rubber", 30),
                new ReturnItem("r2", "WS-A", "rubber", 10),
                new ReturnItem("r1", "WS-A", "rubber", 10),
                new ReturnItem("r4", "WS-A", "rubber", 20),
                new ReturnItem("r3", "WS-A", "rubber", 20),
                new ReturnItem("h1", "WS-A", "handle", 15),
                new ReturnItem("b2", "WS-B", "edge", 40),
                new ReturnItem("b1", "WS-B", "edge", 25)
            };

            var result = TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, returns, 2);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.IsNotNull(result.Output);
            Assert.AreEqual(8L, result.Output.TotalReturns);

            Assert.AreEqual(3, result.Output.FullBatches.Count);
            var f0 = result.Output.FullBatches[0];
            Assert.AreEqual("WS-A", f0.WorkshopId);
            Assert.AreEqual("rubber", f0.FaultTypeId);
            Assert.AreEqual(1, f0.BatchNumber);
            Assert.IsTrue(f0.IsFull);
            Assert.AreEqual(10L, f0.FirstMinute);
            Assert.AreEqual(10L, f0.LastMinute);
            CollectionAssert.AreEqual(new[] { "r1", "r2" }, f0.ReturnIds);

            var f1 = result.Output.FullBatches[1];
            Assert.AreEqual("WS-A", f1.WorkshopId);
            Assert.AreEqual("rubber", f1.FaultTypeId);
            Assert.AreEqual(2, f1.BatchNumber);
            Assert.IsTrue(f1.IsFull);
            Assert.AreEqual(20L, f1.FirstMinute);
            Assert.AreEqual(20L, f1.LastMinute);
            CollectionAssert.AreEqual(new[] { "r3", "r4" }, f1.ReturnIds);

            var f2 = result.Output.FullBatches[2];
            Assert.AreEqual("WS-B", f2.WorkshopId);
            Assert.AreEqual("edge", f2.FaultTypeId);
            Assert.AreEqual(1, f2.BatchNumber);
            Assert.IsTrue(f2.IsFull);
            Assert.AreEqual(25L, f2.FirstMinute);
            Assert.AreEqual(40L, f2.LastMinute);
            CollectionAssert.AreEqual(new[] { "b1", "b2" }, f2.ReturnIds);

            Assert.AreEqual(2, result.Output.Remainders.Count);
            var rem0 = result.Output.Remainders[0];
            Assert.AreEqual("WS-A", rem0.WorkshopId);
            Assert.AreEqual("handle", rem0.FaultTypeId);
            Assert.AreEqual(1, rem0.BatchNumber);
            Assert.IsFalse(rem0.IsFull);
            Assert.AreEqual(15L, rem0.FirstMinute);
            Assert.AreEqual(15L, rem0.LastMinute);
            CollectionAssert.AreEqual(new[] { "h1" }, rem0.ReturnIds);

            var rem1 = result.Output.Remainders[1];
            Assert.AreEqual("WS-A", rem1.WorkshopId);
            Assert.AreEqual("rubber", rem1.FaultTypeId);
            Assert.AreEqual(3, rem1.BatchNumber);
            Assert.IsFalse(rem1.IsFull);
            Assert.AreEqual(30L, rem1.FirstMinute);
            Assert.AreEqual(30L, rem1.LastMinute);
            CollectionAssert.AreEqual(new[] { "r5" }, rem1.ReturnIds);
        }

        [Test]
        public void ExactMultipleOfBatchLimitCreatesNoEmptyBatch()
        {
            var returns = new[]
            {
                new ReturnItem("m6", "WS-A", "rubber", 60),
                new ReturnItem("m2", "WS-A", "rubber", 20),
                new ReturnItem("m4", "WS-A", "rubber", 40),
                new ReturnItem("m1", "WS-A", "rubber", 10),
                new ReturnItem("m5", "WS-A", "rubber", 50),
                new ReturnItem("m3", "WS-A", "rubber", 30)
            };

            var result = TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, returns, 3);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(6L, result.Output.TotalReturns);
            Assert.AreEqual(2, result.Output.FullBatches.Count);
            Assert.AreEqual(0, result.Output.Remainders.Count);
            Assert.AreEqual(1, result.Output.FullBatches[0].BatchNumber);
            CollectionAssert.AreEqual(new[] { "m1", "m2", "m3" }, result.Output.FullBatches[0].ReturnIds);
            Assert.AreEqual(2, result.Output.FullBatches[1].BatchNumber);
            CollectionAssert.AreEqual(new[] { "m4", "m5", "m6" }, result.Output.FullBatches[1].ReturnIds);
        }

        [Test]
        public void OrdinalTieBreakAndCaseSensitiveGroupKeys()
        {
            var workshops = new[] { "ws", "WS" };
            var faultTypes = new[] { "tip", "Tip" };
            var returns = new[]
            {
                new ReturnItem("a", "ws", "tip", 5),
                new ReturnItem("Z", "ws", "tip", 5),
                new ReturnItem("b", "WS", "Tip", 5),
                new ReturnItem("A", "WS", "Tip", 5)
            };

            var result = TableTennisRepairBatch.Group(Pallets, workshops, faultTypes, returns, 2);

            Assert.AreEqual(2, result.Output.FullBatches.Count);
            Assert.AreEqual(0, result.Output.Remainders.Count);
            Assert.AreEqual("WS", result.Output.FullBatches[0].WorkshopId);
            Assert.AreEqual("Tip", result.Output.FullBatches[0].FaultTypeId);
            CollectionAssert.AreEqual(new[] { "A", "b" }, result.Output.FullBatches[0].ReturnIds);
            Assert.AreEqual("ws", result.Output.FullBatches[1].WorkshopId);
            Assert.AreEqual("tip", result.Output.FullBatches[1].FaultTypeId);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Output.FullBatches[1].ReturnIds);
        }

        [Test]
        public void EmptyReturnsAndExtremeBatchLimitProduceNoOverflow()
        {
            var empty = TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, Array.Empty<ReturnItem>(), 1);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Verdict);
            Assert.AreEqual(0L, empty.Output.TotalReturns);
            Assert.AreEqual(0, empty.Output.FullBatches.Count);
            Assert.AreEqual(0, empty.Output.Remainders.Count);

            var single = new[] { new ReturnItem("x1", "WS-A", "edge", long.MaxValue) };
            var huge = TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, single, long.MaxValue);
            Assert.AreEqual(1L, huge.Output.TotalReturns);
            Assert.AreEqual(0, huge.Output.FullBatches.Count);
            Assert.AreEqual(1, huge.Output.Remainders.Count);
            Assert.AreEqual(long.MaxValue, huge.Output.Remainders[0].FirstMinute);
            CollectionAssert.AreEqual(new[] { "x1" }, huge.Output.Remainders[0].ReturnIds);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = TableTennisRepairBatch.Group(null, null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownBits = TableTennisRepairBatch.Group((CargoFit.Feature)8, null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.IsNull(unknownBits.Output);

            var incompatible = TableTennisRepairBatch.Group(CargoFit.Feature.None, null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatible.MissingFeatures);
            Assert.IsNull(incompatible.Output);

            var compatibleExtra = TableTennisRepairBatch.Group(
                Pallets | CargoFit.Feature.Refrigeration,
                Workshops,
                FaultTypes,
                Array.Empty<ReturnItem>(),
                2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.IsNotNull(compatibleExtra.Output);
        }

        [Test]
        public void RejectsInvalidReferencesRangesAndDuplicates()
        {
            var empty = Array.Empty<ReturnItem>();
            var valid = new ReturnItem("r1", "WS-A", "rubber", 0);

            Assert.Throws<ArgumentNullException>(() =>
                TableTennisRepairBatch.Group(Pallets, null, FaultTypes, empty, 2));
            Assert.Throws<ArgumentNullException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, null, empty, 2));
            Assert.Throws<ArgumentNullException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, null, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, empty, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes, empty, -3));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, new[] { "WS-A", "WS-A" }, FaultTypes, empty, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, new[] { " WS-A" }, FaultTypes, empty, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, new[] { " " }, empty, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, new[] { "rubber", "rubber" }, empty, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes,
                    new[] { new ReturnItem("r1 ", "WS-A", "rubber", 0) }, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes,
                    new[] { valid, valid }, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes,
                    new[] { new ReturnItem("r1", "WS-MISSING", "rubber", 0) }, 2));
            Assert.Throws<ArgumentException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes,
                    new[] { new ReturnItem("r1", "WS-A", "frame", 0) }, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TableTennisRepairBatch.Group(Pallets, Workshops, FaultTypes,
                    new[] { new ReturnItem("r1", "WS-A", "rubber", -1) }, 2));
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var workshops = new[] { "WS-B", "WS-A" };
            var faultTypes = new[] { "rubber", "handle" };
            var returns = new[]
            {
                new ReturnItem("r3", "WS-A", "rubber", 20),
                new ReturnItem("r1", "WS-A", "rubber", 10),
                new ReturnItem("r2", "WS-A", "rubber", 10)
            };

            var origWorkshops = (string[])workshops.Clone();
            var origFaultTypes = (string[])faultTypes.Clone();
            var origReturns = (ReturnItem[])returns.Clone();

            var first = TableTennisRepairBatch.Group(Pallets, workshops, faultTypes, returns, 2);
            var second = TableTennisRepairBatch.Group(Pallets, workshops, faultTypes, returns, 2);

            Assert.AreEqual(first.Output.TotalReturns, second.Output.TotalReturns);
            Assert.AreEqual(first.Output.FullBatches.Count, second.Output.FullBatches.Count);
            Assert.AreEqual(first.Output.Remainders.Count, second.Output.Remainders.Count);
            CollectionAssert.AreEqual(first.Output.FullBatches[0].ReturnIds, second.Output.FullBatches[0].ReturnIds);
            CollectionAssert.AreEqual(first.Output.Remainders[0].ReturnIds, second.Output.Remainders[0].ReturnIds);
            CollectionAssert.AreEqual(origWorkshops, workshops);
            CollectionAssert.AreEqual(origFaultTypes, faultTypes);
            CollectionAssert.AreEqual(origReturns, returns);
        }
    }
}
