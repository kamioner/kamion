using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageWheelPairs;

namespace Game.Tests.EditMode
{
    public class B8908Tests
    {
        // WORKING_VALUE — fikcyjne identyfikatory ewidencji.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Wheel[] Stock() => new[]
        {
            new Wheel("r2", "A", "K", Side.Rear),
            new Wheel("f2", "A", "K", Side.Front),
            new Wheel("r3", "A", "K", Side.Rear),
            new Wheel("f10", "A", "K", Side.Front),
            new Wheel("r10", "A", "K", Side.Rear),
            new Wheel("f3", "A", "k", Side.Front)
        };

        [Test]
        public void OrdersBothSidesOrdinallyAndKeepsExactCodes()
        {
            var result = Build(Pallets | CargoFit.Feature.Refrigeration, Stock());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { "f10/r10", "f2/r2" },
                result.Plan.Pairs.Select(p => p.Front.Id + "/" + p.Rear.Id));
            CollectionAssert.AreEqual(new[] { "f3", "r3" }, result.Plan.Unpaired.Select(w => w.Id));
        }

        [Test]
        public void SameCodeCannotBridgeTeams()
        {
            var plan = Build(Pallets, new[]
            {
                new Wheel("b", "B", "K", Side.Rear),
                new Wheel("a", "A", "K", Side.Front)
            }).Plan;
            Assert.IsEmpty(plan.Pairs);
            CollectionAssert.AreEqual(new[] { "a", "b" }, plan.Unpaired.Select(w => w.Id));
        }

        [Test]
        public void BlocksBeforeReadingInventory()
        {
            var unknown = Build(null, null);
            var incompatible = Build(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsMalformedInventory()
        {
            Assert.Throws<ArgumentNullException>(() => Build(Pallets, null));
            Assert.Throws<ArgumentException>(() => Build(Pallets, new[]
            {
                new Wheel("x", "A", "K", Side.Front), new Wheel("x", "B", "K", Side.Rear)
            }));
            foreach (var bad in new[]
            {
                new Wheel(null, "A", "K", Side.Front),
                new Wheel("x", " ", "K", Side.Front),
                new Wheel("x", "A", "", Side.Front),
                new Wheel("x", "A", "K", (Side)99)
            })
                Assert.Throws<ArgumentException>(() => Build(Pallets, new[] { bad }));
        }

        [Test]
        public void RepeatableWithoutMutatingInput()
        {
            var stock = Stock();
            var first = Build(Pallets, stock).Plan;
            CollectionAssert.AreEqual(Stock(), stock);
            var second = Build(Pallets, stock.Reverse().ToArray()).Plan;
            CollectionAssert.AreEqual(first.Pairs, second.Pairs);
            CollectionAssert.AreEqual(first.Unpaired, second.Unpaired);
        }
    }
}
