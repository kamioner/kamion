using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyRecall;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // B-4114. All example data are WORKING_VALUE.
    public sealed class B4114Tests
    {
        private static readonly Movement[] Empty = Array.Empty<Movement>();

        [Test]
        public void RepeatedEventsStayWithTheirStoreAndBatch()
        {
            var stores = new[] { "a", "Z" };
            var deliveries = new[]
            {
                new Movement("a", "M", 5), new Movement("Z", "M", 3),
                new Movement("a", "M", 5), new Movement("Z", "m", 12)
            };
            var returns = new[]
            {
                new Movement("Z", "M", 9), new Movement("a", "M", 2),
                new Movement("a", "M", 2), new Movement("Z", "m", 1)
            };
            var originalDeliveries = (Movement[])deliveries.Clone();
            var originalReturns = (Movement[])returns.Clone();
            var first = Calculate(Feature.Pallets | Feature.Refrigeration, "M", stores, deliveries, returns);
            var second = Calculate(Feature.Pallets, "m", stores, deliveries, returns);
            Assert.AreEqual(Outcome.Ready, first.Status);
            Assert.AreEqual(2, first.Stores.Count);
            Assert.AreEqual("Z", first.Stores[0].StoreId);
            Assert.AreEqual(0L, first.Stores[0].ToCollect);
            Assert.AreEqual(6L, first.Stores[0].ExcessReturns);
            Assert.AreEqual("a", first.Stores[1].StoreId);
            Assert.AreEqual(6L, first.Stores[1].ToCollect);
            Assert.AreEqual(0L, first.Stores[1].ExcessReturns);
            Assert.AreEqual(Outcome.Ready, second.Status);
            Assert.AreEqual(11L, second.Stores[0].ToCollect);
            Assert.AreEqual(0L, second.Stores[1].ToCollect);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, stores);
            CollectionAssert.AreEqual(originalDeliveries, deliveries);
            CollectionAssert.AreEqual(originalReturns, returns);
        }

        [Test]
        public void FullyReturnedAndReturnOnlyStoresHaveNoPickup()
        {
            var result = Calculate(Feature.Pallets, "M", new[] { "A", "B" },
                new[] { new Movement("A", "M", 7) },
                new[] { new Movement("A", "M", 7), new Movement("B", "M", long.MaxValue) });
            Assert.AreEqual(Outcome.NothingToCollect, result.Status);
            Assert.AreEqual(0L, result.Stores[0].ToCollect);
            Assert.AreEqual(0L, result.Stores[0].ExcessReturns);
            Assert.AreEqual(0L, result.Stores[1].ToCollect);
            Assert.AreEqual(long.MaxValue, result.Stores[1].ExcessReturns);
        }

        [Test]
        public void MissingBatchIsValid()
        {
            var result = Calculate(Feature.Pallets, "M", new[] { "A" }, Empty, Empty);
            Assert.AreEqual(Outcome.NothingToCollect, result.Status);
            Assert.AreEqual(0L, result.Stores[0].ToCollect);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Calculate(null, null, null, null, null).Status);
            Assert.AreEqual(Outcome.Unknown, Calculate((Feature)128, null, null, null, null).Status);
            var blocked = Calculate(Feature.Refrigeration, null, null, null, null);
            Assert.AreEqual(Outcome.Incompatible, blocked.Status);
            Assert.AreEqual(0, blocked.Stores.Count);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndMissingInputs()
        {
            var ids = new[] { "A" };
            Invalid(" ", ids, Empty, Empty);
            Invalid(null, ids, Empty, Empty);
            Invalid("M", null, Empty, Empty);
            Invalid("M", new[] { "A", "A" }, Empty, Empty);
            Invalid("M", new[] { "" }, Empty, Empty);
            Invalid("M", ids, null, Empty);
            Invalid("M", ids, Empty, null);
        }

        [Test]
        public void RejectsInvalidMovementsWithoutPartialRows()
        {
            var ids = new[] { "A" };
            var valid = new[] { new Movement("A", "M", 1) };
            Invalid("M", ids, valid, new[] { new Movement("B", "M", 1) });
            Invalid("M", ids, valid, new[] { new Movement(" ", "M", 1) });
            Invalid("M", ids, valid, new[] { new Movement("A", "", 1) });
            Invalid("M", ids, valid, new[] { new Movement("A", "M", -1) });
            Invalid("M", ids, new[] { new Movement("A", "m", 0) }, Empty);
        }

        [Test]
        public void ChecksBothSumsBeforeSubtraction()
        {
            var ids = new[] { "A" };
            var max = new[] { new Movement("A", "M", long.MaxValue) };
            var overflow = new[] { max[0], new Movement("A", "M", 1) };
            Assert.AreEqual(long.MaxValue, Calculate(Feature.Pallets, "M", ids, max, Empty).Stores[0].ToCollect);
            Invalid("M", ids, overflow, max);
            Invalid("M", ids, max, overflow);
        }

        private static void Invalid(string batch, string[] ids, Movement[] deliveries, Movement[] returns)
        {
            var result = Calculate(Feature.Pallets, batch, ids, deliveries, returns);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Stores.Count);
        }
    }
}
