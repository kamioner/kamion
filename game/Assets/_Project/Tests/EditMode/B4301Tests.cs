using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageFreightKit;

namespace Game.Tests
{
    // B-4301. All example quantities are WORKING_VALUE.
    public sealed class B4301Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Line[] Empty = Array.Empty<Line>();

        private static Kit Group(string id, long stages, params Line[] lines)
            => new Kit(id, stages, lines);

        [Test]
        public void SharedSkuUsesStockOnceAndKeepsOrdinalOrder()
        {
            var lines = new[] { new Line("a", 3), new Line("Z", 2), new Line("B", 1) };
            var kits = new[] { Group("two", 2, lines), Group("one", 3, new Line("Z", 1)) };
            var stock = new[] { new Line("x", 4), new Line("Z", 5), new Line("B", 3) };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, kits, stock);

            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(new[] { new Line("Z", 2), new Line("a", 6) }, result.Missing);
            Assert.AreEqual(new[] { new Line("B", 1), new Line("x", 4) }, result.Surplus);
            Assert.AreEqual("two", kits[0].Id);
            Assert.AreEqual(new Line("a", 3), lines[0]);
            Assert.AreEqual(new Line("x", 4), stock[0]);
        }

        [Test]
        public void EmptyStockMeansFullShortage()
        {
            var result = Check(Pallets, new[] { Group("s", 3, new Line("A", 2)) }, Empty);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(new[] { new Line("A", 6) }, result.Missing);
            Assert.AreEqual(0, result.Surplus.Count);
        }

        [Test]
        public void ExactMatchAndUnusedStockAtLimit()
        {
            var kits = new[] { Group("s", long.MaxValue, new Line("A", 1)) };
            var stock = new[] { new Line("A", long.MaxValue), new Line("a", long.MaxValue), new Line("B", 0) };
            var result = Check(Pallets, kits, stock);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(new[] { new Line("a", long.MaxValue) }, result.Surplus);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Check(null, null, null).State);
            Assert.AreEqual(Status.Unknown, Check((CargoFit.Feature)8, null, null).State);
            var result = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(Status.Incompatible, result.State);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(0, result.Surplus.Count);
        }

        [Test]
        public void InvalidDefinitionsAreNotShortages()
        {
            var a = new Line("A", 1);
            var valid = Group("s", 1, a);
            var kits = new[] { valid };
            Assert.AreEqual(Status.InvalidData, Check(Pallets, null, Empty).State);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, Array.Empty<Kit>(), Empty).State);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, kits, null).State);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, new[] { valid, valid }, Empty).State);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, kits, new[] { a, a }).State);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, kits, new[] { new Line("", 1) }).State);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, kits, new[] { new Line("A", -1) }).State);
            foreach (var bad in new[]
            {
                Group(" ", 1, a), Group("s", 0, a), Group("s", -1, a),
                Group("s", 1), Group("s", 1, null), Group("s", 1, a, a),
                Group("s", 1, new Line(null, 1)), Group("s", 1, new Line("A", 0)),
                Group("s", 1, new Line("A", -1))
            })
                Assert.AreEqual(Status.InvalidData, Check(Pallets, new[] { bad }, Empty).State);
        }

        [Test]
        public void ProductAndSumOverflowReturnNoPartialBalance()
        {
            var max = new Line("A", long.MaxValue);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, new[] { Group("s", 2, max) }, Empty).State);
            var kits = new[] { Group("s", 1, max), Group("t", 1, new Line("A", 1)) };
            var result = Check(Pallets, kits, new[] { max });
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(0, result.Surplus.Count);
        }
    }
}
