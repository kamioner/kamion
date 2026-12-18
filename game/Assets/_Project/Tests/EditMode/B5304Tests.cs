using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LoomYarn;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders and inventory.
    public class B5304Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Result Order(long grams, params Batch[] batches)
        {
            var result = Plan(Pallets, "len", grams, batches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            return result.Operation.Value;
        }

        [Test]
        public void ExcessBeforeCountAndOnlyRequestedColor()
        {
            var r = Order(101, new Batch("A", "LEN", 101, 1),
                new Batch("B", "len", 110, 1), new Batch("C", "len", 34, 9));
            Assert.AreEqual(Outcome.Planned, r.Status);
            Assert.AreEqual("C", r.BatchId);
            Assert.AreEqual(3, r.Skeins);
            Assert.AreEqual(102L, r.ShippedGrams);
            Assert.AreEqual(1L, r.ExcessGrams);
            Assert.AreEqual(0L, r.ShortageGrams);
        }

        [Test]
        public void ExactStockThenCountThenOrdinalWithoutMutation()
        {
            var a = new Batch("a", "len", 50, 2);
            var z = new Batch("Z", "len", 50, 2);
            var small = new Batch("A", "len", 25, 4);
            var stock = new[] { a, small, z };
            var r = Order(100, stock);
            Assert.AreEqual("Z", r.BatchId);
            Assert.AreEqual(2, r.Skeins);
            Assert.AreEqual(0L, r.ExcessGrams);
            Assert.AreEqual(r, Order(100, stock));
            Assert.AreEqual(r, Order(100, z, small, a));
            CollectionAssert.AreEqual(new[] { a, small, z }, stock);
        }

        [Test]
        public void TwoBatchesWouldCoverButCannotMix()
        {
            var r = Order(101, new Batch("A", "len", 50, 1), new Batch("B", "len", 50, 2));
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual("B", r.BatchId);
            Assert.AreEqual(1L, r.ShortageGrams);
            Assert.AreEqual(0, r.Skeins);
            Assert.AreEqual(0L, r.ShippedGrams);
        }

        [Test]
        public void ShortageTieIsOrdinal()
        {
            var r = Order(200, new Batch("a", "len", 25, 2), new Batch("Z", "len", 50, 1));
            Assert.AreEqual("Z", r.BatchId);
            Assert.AreEqual(150L, r.ShortageGrams);
        }

        [Test]
        public void MissingColorOrEmptyStock()
        {
            Assert.AreEqual(Outcome.Infeasible, Order(1).Status);
            Assert.AreEqual(1L, Order(1, new Batch("A", "len", 2, 0)).ShortageGrams);
            Assert.IsNull(Order(1, new Batch("A", "inne", 1, 1)).BatchId);
            Assert.AreEqual(1, Order(1, new Batch("A", "len", 2, 1)).Skeins);
        }

        [Test]
        public void FullIntegerRange()
        {
            const int m = int.MaxValue;
            const long mass = (long)m * m;
            var b = new Batch("A", "len", m, m);
            Assert.AreEqual(m, Order(mass, b).Skeins);
            Assert.AreEqual(mass, Order(mass - 1, b).ShippedGrams);
            Assert.AreEqual(long.MaxValue - mass, Order(long.MaxValue, b).ShortageGrams);
        }

        [Test]
        public void InvalidRequest()
        {
            Assert.AreEqual(Outcome.InvalidData, Order(0).Status);
            Assert.AreEqual(Outcome.InvalidData, Order(long.MinValue).Status);
            Assert.AreEqual(Outcome.InvalidData, Order(1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, " ", 1, new Batch[0]).Operation.Value.Status);
        }

        [Test]
        public void ValidateEvenAfterExactMatchAndAcrossColors()
        {
            var b = new Batch("A", "len", 1, 1);
            Assert.AreEqual(Outcome.InvalidData, Order(1, b, new Batch("A", "inne", 1, 2)).Status);
            Assert.AreEqual(Outcome.InvalidData, Order(1, b, new Batch(" ", "len", 1, 2)).Status);
            Assert.AreEqual(Outcome.InvalidData, Order(1, b, new Batch("B", null, 1, 2)).Status);
            Assert.AreEqual(Outcome.InvalidData, Order(1, b, new Batch("B", "inne", 0, 2)).Status);
            Assert.AreEqual(Outcome.InvalidData, Order(1, b, new Batch("B", "len", 1, -1)).Status);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Plan(null, null, 0, null);
            var badFlag = Plan((CargoFit.Feature)8, null, 0, null);
            var incompatible = Plan(CargoFit.Feature.None, null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Operation);
            Assert.AreEqual(CargoFit.Verdict.Unknown, badFlag.Verdict);
            Assert.IsNull(badFlag.Operation);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Operation);
        }
    }
}
