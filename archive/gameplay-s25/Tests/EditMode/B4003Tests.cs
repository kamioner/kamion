using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintInsert;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B4003Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TiedLimitsAndSurplus()
        {
            var input = new[] {
                new Requirement("a", 14, 3),
                new Requirement("Z", 9, 2),
                new Requirement("b", 23, 4)
            };
            var plan = Plan(Pallets, 10, input);
            Assert.AreEqual(Decision.Ready, plan.Status);
            Assert.AreEqual(4L, plan.Complete);
            Assert.AreEqual(3, plan.Balances.Count);
            Assert.AreEqual(("Z", 1L, 1L, true), Values(plan.Balances[0]));
            Assert.AreEqual(("a", 2L, 2L, true), Values(plan.Balances[1]));
            Assert.AreEqual(("b", 7L, 3L, false), Values(plan.Balances[2]));
            Assert.AreEqual("a", input[0].Id);
        }

        static (string, long, long, bool) Values(Balance b) =>
            (b.Id, b.Remaining, b.Remainder, b.IsLimiting);

        [Test]
        public void NoRequirements()
        {
            var plan = Plan(Pallets, 17, new Requirement[0]);
            Assert.AreEqual(Decision.Ready, plan.Status);
            Assert.AreEqual(17L, plan.Complete);
            Assert.AreEqual(0, plan.Balances.Count);
        }

        [Test]
        public void RunCapsProduction()
        {
            var plan = Plan(Pallets, 2, new[] {
                new Requirement("A", 5, 2), new Requirement("B", 12, 3)
            });
            Assert.AreEqual(2L, plan.Complete);
            Assert.AreEqual(("A", 1L, 1L, true), Values(plan.Balances[0]));
            Assert.AreEqual(("B", 6L, 0L, false), Values(plan.Balances[1]));
        }

        [Test]
        public void ZeroCapacity()
        {
            var items = new[] { new Requirement("X", 1, 2) };
            var plan = Plan(Pallets, 5, items);
            Assert.AreEqual(Decision.Infeasible, plan.Status);
            Assert.AreEqual(0L, plan.Complete);
            Assert.AreEqual(("X", 1L, 1L, true), Values(plan.Balances[0]));
            Assert.AreEqual(Decision.Ready, Plan(Pallets, 0, items).Status);
        }

        [Test]
        public void MaximumCounts()
        {
            const long max = long.MaxValue;
            var plan = Plan(Pallets, max, new[] { new Requirement("X", max, max) });
            Assert.AreEqual(1L, plan.Complete);
            Assert.AreEqual(0L, plan.Balances[0].Remaining);
            Assert.AreEqual(max, Plan(Pallets, max, new[] { new Requirement("X", max, 1) }).Complete);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var x = new Requirement("X", 0, 1);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, -1, new[] { x }).Status);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, 1, null).Status);
            Assert.AreEqual(Decision.InvalidData, Plan(Pallets, 1, new[] { x, x }).Status);
            foreach (var bad in new[] {
                new Requirement(null, 1, 1), new Requirement("", 1, 1),
                new Requirement(" ", 1, 1), new Requirement("Y", -1, 1),
                new Requirement("Y", 1, 0), new Requirement("Y", 1, -1)
            })
                Assert.AreEqual(Decision.InvalidData, Plan(Pallets, 1, new[] { x, bad }).Status);
        }

        [Test]
        public void CargoBeforeValidation()
        {
            var unknown = Plan(null, -1, null);
            var blocked = Plan(CargoFit.Feature.None, -1, null);
            Assert.AreEqual(Decision.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Balances.Count);
            Assert.AreEqual(Decision.Incompatible, blocked.Status);
            Assert.AreEqual(0, blocked.Balances.Count);
            Assert.AreEqual(Decision.Unknown, Plan((CargoFit.Feature)128, 1, null).Status);
        }
    }
}
