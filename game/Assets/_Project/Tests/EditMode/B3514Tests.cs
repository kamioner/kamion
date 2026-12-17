using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarryBeltSwitch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE scenarios
    public class B3514Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly Order[] Empty = new Order[0];

        [Test]
        public void MinimizesSwitchesBeforeComparingIds()
        {
            var a = new[] { new Order("A", "x"), new Order("B", "y"), new Order("C", "x") };
            var b = new[] { new Order("D", "y"), new Order("E", "x") };
            var plan = Plan(Bulk, "x", a, b);
            Assert.AreEqual(Status.Success, plan.Status);
            Assert.AreEqual(2, plan.Changes);
            CollectionAssert.AreEqual(new[] { "A", "B", "D", "C", "E" }, plan.Ids);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, System.Array.ConvertAll(a, o => o.Id));
            CollectionAssert.AreEqual(new[] { "D", "E" }, System.Array.ConvertAll(b, o => o.Id));
        }

        [Test]
        public void BreaksTiesOrdinallyAfterCommonPrefix()
        {
            var plan = Plan(Bulk, "x", new[] { new Order("0", "x"), new Order("a", "x") },
                new[] { new Order("Z", "x") });
            Assert.AreEqual(0, plan.Changes);
            CollectionAssert.AreEqual(new[] { "0", "Z", "a" }, plan.Ids);
        }

        [Test]
        public void EmptyQueuesPreserveOrderAndCountInitialChange()
        {
            var orders = new[] { new Order("Z", "y"), new Order("A", "x") };
            foreach (var plan in new[] { Plan(Bulk, "x", Empty, orders), Plan(Bulk, "x", orders, Empty) })
            {
                Assert.AreEqual(2, plan.Changes);
                CollectionAssert.AreEqual(new[] { "Z", "A" }, plan.Ids);
            }
            var empty = Plan(Bulk, "x", Empty, Empty);
            Assert.AreEqual(Status.Success, empty.Status);
            Assert.AreEqual(0, empty.Changes);
            Assert.AreEqual(0, empty.Ids.Count);
        }

        [Test]
        public void RejectsInvalidScenario()
        {
            var orders = new[] { new Order("A", "x") };
            Assert.AreEqual(Status.InvalidInput, Plan(Bulk, "x", null, Empty).Status);
            Assert.AreEqual(Status.InvalidInput, Plan(Bulk, " ", Empty, Empty).Status);
            Assert.AreEqual(Status.InvalidInput, Plan(Bulk, "x", orders, orders).Status);
            Assert.AreEqual(Status.InvalidInput, Plan(Bulk, "x", new[] { new Order("", "x") }, Empty).Status);
            Assert.AreEqual(Status.InvalidInput, Plan(Bulk, "x", Empty, new[] { new Order("B", " ") }).Status);
            var large = new Order[46341];
            Assert.AreEqual(Status.InvalidInput, Plan(Bulk, "x", large, large).Status);
        }

        [Test]
        public void ChecksCargoBeforeReadingQueues()
        {
            var unknown = Plan(null, null, null, null);
            var incompatible = Plan(CargoFit.Feature.Pallets, null, null, null);
            Assert.AreEqual(Status.Unknown, unknown.Status);
            Assert.AreEqual(Status.Incompatible, incompatible.Status);
            Assert.AreEqual(null, unknown.Changes);
            Assert.AreEqual(null, incompatible.Changes);
            Assert.AreEqual(0, unknown.Ids.Count);
            Assert.AreEqual(0, incompatible.Ids.Count);
        }
    }
}
