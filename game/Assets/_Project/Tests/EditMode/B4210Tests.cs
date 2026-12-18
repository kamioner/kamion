using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryCaseMix;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders and stock.
    public class B4210Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShortageLeavesEverySkuForNextStore()
        {
            var stock = new[] { new Stock("a", 9), new Stock("B", 4) };
            var orders = new[]
            {
                new Order("Z", new Line("a", 3, 3), new Line("B", 1, 5)),
                new Order("Y", new Line("a", 2, 3), new Line("B", 2, 2), new Line("a", 1, 3)),
                new Order("A", new Line("a", 1, 1))
            };
            var result = Pack(Pallets | CargoFit.Feature.Refrigeration, stock, orders);
            Assert.AreEqual(Status.Compatible, result.State);
            Assert.AreEqual("Y", string.Join(",", result.Packed));
            Assert.AreEqual("Z,A", string.Join(",", result.Skipped));
            Assert.AreEqual(0L, result.Remaining["a"]);
            Assert.AreEqual(0L, result.Remaining["B"]);
            Assert.AreEqual("B,a", string.Join(",", result.Remaining.Keys));
            Assert.AreEqual(9L, stock[0].Jars);
            Assert.AreEqual("Z", orders[0].Id);
            Assert.AreEqual(2L, orders[1].Lines[0].Cases);
        }

        [Test]
        public void IndividuallyAffordableLinesExceedStockTogether()
        {
            var result = Pack(Pallets, new[] { new Stock("A", 10) }, new[]
            {
                new Order("1", new Line("A", 2, 3), new Line("A", 1, 5)),
                new Order("2", new Line("a", 1, 1))
            });
            Assert.AreEqual(Status.Compatible, result.State);
            Assert.AreEqual(0, result.Packed.Count);
            Assert.AreEqual("1,2", string.Join(",", result.Skipped));
            Assert.AreEqual(10L, result.Remaining["A"]);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Pack(null, null, null).State);
            Assert.AreEqual(Status.Unknown, Pack((CargoFit.Feature)8, null, null).State);
            Assert.AreEqual(Status.Incompatible, Pack(CargoFit.Feature.None, null, null).State);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, null, null).State);
        }

        [Test]
        public void InvalidDefinitionsDiscardEarlierAllocation()
        {
            var stock = new[] { new Stock("A", 1) };
            var valid = new Order("1", new Line("A", 1, 1));
            var duplicate = Pack(Pallets, stock, new[] { valid, valid });
            Assert.AreEqual(Status.InvalidData, duplicate.State);
            Assert.AreEqual(0, duplicate.Packed.Count);
            Assert.AreEqual(0, duplicate.Remaining.Count);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, new[] { stock[0], stock[0] }, new[] { valid }).State);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, new[] { new Stock("", 1) }, new[] { valid }).State);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, new[] { new Stock("A", -1) }, new[] { valid }).State);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, stock, new[] { new Order(" ", valid.Lines[0]) }).State);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, stock, new[] { new Order("1") }).State);
            Assert.AreEqual(Status.InvalidData, Pack(Pallets, stock, new[] { new Order("1", null) }).State);
        }

        [Test]
        public void ValidateLinesAndBothOverflowPaths()
        {
            Status Run(params Line[] lines) =>
                Pack(Pallets, new[] { new Stock("A", long.MaxValue) }, new[] { new Order("1", lines) }).State;

            Assert.AreEqual(Status.InvalidData, Run(new Line(null, 1, 1)));
            Assert.AreEqual(Status.InvalidData, Run(new Line("A", 0, 1)));
            Assert.AreEqual(Status.InvalidData, Run(new Line("A", 1, -1)));
            Assert.AreEqual(Status.InvalidData, Run(new Line("A", long.MaxValue, 2)));
            Assert.AreEqual(Status.InvalidData, Run(new Line("A", long.MaxValue, 1), new Line("A", 1, 1)));
            Assert.AreEqual(Status.Compatible, Run(new Line("A", long.MaxValue - 1, 1), new Line("A", 1, 1)));
        }
    }
}
