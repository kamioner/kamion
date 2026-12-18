using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlassArtBatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic colors, batch IDs and quantities.
    public class B5512Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Select(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsFalse(unknown.InvalidData);
            Assert.IsNull(unknown.Choices);
            var incompatible = Select(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsFalse(incompatible.InvalidData);
            Assert.IsNull(incompatible.Choices);
        }

        [Test]
        public void SmallestCoverAndExactMatchFollowDemandOrder()
        {
            var result = Select(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Demand("red", 5), new Demand("blue", 3) },
                new[] { new Batch("A", "blue", 3), new Batch("B", "red", 9),
                    new Batch("C", "red", 6), new Batch("D", "red", 4), new Batch("E", "blue", 4) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsFalse(result.InvalidData);
            Assert.AreEqual(2, result.Choices.Count);
            Assert.AreEqual("red", result.Choices[0].ColorId);
            Assert.AreEqual("C", result.Choices[0].SelectedBatchId);
            Assert.AreEqual(1L, result.Choices[0].Surplus);
            Assert.AreEqual(0L, result.Choices[0].Shortage);
            Assert.AreEqual("A", result.Choices[1].SelectedBatchId);
            Assert.AreEqual(0L, result.Choices[1].Surplus);
        }

        [Test]
        public void SmallerBatchesCannotCombineAndAbsentColorLacksEntireDemand()
        {
            var result = Select(Pallets, new[] { new Demand("red", 8), new Demand("blue", 2) },
                new[] { new Batch("A", "red", 5), new Batch("B", "red", 4) });
            Assert.IsFalse(result.InvalidData);
            Assert.IsNull(result.Choices[0].SelectedBatchId);
            Assert.AreEqual(3L, result.Choices[0].Shortage);
            Assert.AreEqual(0L, result.Choices[0].Surplus);
            Assert.IsNull(result.Choices[1].SelectedBatchId);
            Assert.AreEqual(2L, result.Choices[1].Shortage);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReorderingStock()
        {
            var demand = new[] { new Demand("red", 2) };
            var a = new Batch("a", "red", 3);
            var z = new Batch("Z", "red", 3);
            var stock = new[] { a, z };
            Assert.AreEqual("Z", Select(Pallets, demand, stock).Choices[0].SelectedBatchId);
            Assert.AreEqual("a", stock[0].Id);
            Assert.AreEqual("Z", Select(Pallets, demand, stock).Choices[0].SelectedBatchId);
            Assert.AreEqual("Z", Select(Pallets, demand, new[] { z, a }).Choices[0].SelectedBatchId);
        }

        [Test]
        public void ExtremeQuantitiesNeedNoSum()
        {
            var demand = new[] { new Demand("red", long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Select(Pallets, demand, Array.Empty<Batch>()).Choices[0].Shortage);
            var stock = new[] { new Batch("A", "red", long.MaxValue), new Batch("B", "red", long.MaxValue) };
            Assert.AreEqual(long.MaxValue - 1, Select(Pallets, new[] { new Demand("red", 1) }, stock).Choices[0].Surplus);
        }

        [Test]
        public void RejectsMalformedDefinitionsWithoutPartialResults()
        {
            var demand = new[] { new Demand("red", 1) };
            var stock = new[] { new Batch("A", "red", 1) };
            Invalid(null, stock);
            Invalid(demand, null);
            Invalid(Array.Empty<Demand>(), stock);
            Invalid(new[] { new Demand(" ", 1) }, Array.Empty<Batch>());
            Invalid(new[] { new Demand("red", 0) }, stock);
            Invalid(new[] { demand[0], demand[0] }, stock);
            Invalid(demand, new[] { new Batch(null, "red", 1) });
            Invalid(demand, new[] { new Batch("B", null, 1) });
            Invalid(demand, new[] { new Batch("B", "red", long.MinValue) });
            Invalid(demand, new[] { stock[0], new Batch("B", "Red", 1) });
            Invalid(demand, new[] { stock[0], stock[0] });
        }

        private static void Invalid(Demand[] demand, Batch[] stock)
        {
            var result = Select(Pallets, demand, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsTrue(result.InvalidData);
            Assert.IsNull(result.Choices);
        }
    }
}
