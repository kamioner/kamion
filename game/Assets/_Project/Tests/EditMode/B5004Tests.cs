using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkMats;

namespace Game.Tests.EditMode
{
    // All scenario dimensions are WORKING_VALUE in mm.
    public class B5004Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentShortestThenOrdinalAndPreservesInputs()
        {
            var rolls = new[] { new Length("a", 900), new Length("Z", 600) };
            var order = new[] { new Length("z", 300), new Length("b", 400), new Length("a", 300) };
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, 800, rolls, order);
            Assert.AreEqual(Status.Complete, plan.State);
            Assert.IsNull(plan.FirstMissing);
            Assert.AreEqual(3, plan.Cuts.Count);
            Assert.AreEqual("z", plan.Cuts[0].Strip.Id);
            Assert.AreEqual("Z", plan.Cuts[0].RollId);
            Assert.AreEqual("a", plan.Cuts[1].RollId);
            Assert.AreEqual("Z", plan.Cuts[2].RollId);
            Assert.AreEqual(new Length("Z", 0), plan.Remainders[0]);
            Assert.AreEqual(new Length("a", 500), plan.Remainders[1]);
            var again = Plan(Pallets, 800, rolls, order);
            CollectionAssert.AreEqual(plan.Cuts, again.Cuts);
            CollectionAssert.AreEqual(plan.Remainders, again.Remainders);
            Assert.AreEqual(new Length("a", 900), rolls[0]);
            Assert.AreEqual(new Length("Z", 600), rolls[1]);
            Assert.AreEqual(new Length("z", 300), order[0]);
        }

        [Test]
        public void BreaksEqualLengthsByOrdinalAndExhaustsBoth()
        {
            var rolls = new[] { new Length("a", 1), new Length("Z", 1) };
            var plan = Plan(Pallets, 1, rolls, rolls);
            Assert.AreEqual(Status.Complete, plan.State);
            Assert.AreEqual("Z", plan.Cuts[0].RollId);
            Assert.AreEqual("a", plan.Cuts[1].RollId);
            Assert.AreEqual(0L, plan.Remainders[0].Mm);
            Assert.AreEqual(0L, plan.Remainders[1].Mm);
        }

        [Test]
        public void StopsAtFirstFragmentedShortage()
        {
            var rolls = new[] { new Length("A", 600), new Length("B", 400) };
            var order = new[] { new Length("x", 100), new Length("z", 601), new Length("a", 999) };
            var result = Plan(Pallets, 800, rolls, order);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(order[1], result.FirstMissing.Value);
            Assert.AreEqual(0, result.Cuts.Count);
            Assert.AreEqual(0, result.Remainders.Count);
        }

        [Test]
        public void HandlesMaximumWithoutSummingStock()
        {
            var rolls = new[] { new Length("A", long.MaxValue), new Length("B", 1) };
            var result = Plan(Pallets, 1, rolls, new[] { new Length("x", long.MaxValue) });
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(0L, result.Remainders[0].Mm);
            Assert.AreEqual(1L, result.Remainders[1].Mm);
        }

        [Test]
        public void RejectsBadDefinitionsBeforePlanning()
        {
            var items = new[] { new Length("A", 1) };
            var duplicates = new[] { items[0], items[0] };
            var empty = new Length[0];
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 0, items, items).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, null, items).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, items, null).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, duplicates, items).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, empty, duplicates).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, new[] { new Length(null, 1) }, items).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, items, new[] { new Length(" ", 1) }).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, new[] { new Length("A", 0) }, items).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, items, new[] { new Length("x", -1) }).State);
            Assert.AreEqual(Status.Shortage, Plan(Pallets, 1, empty, items).State);
            Assert.AreEqual(Status.Complete, Plan(Pallets, 1, items, empty).State);
        }

        [Test]
        public void ChecksPalletsBeforeDimensions()
        {
            var unknown = Plan(null, 0, null, null);
            var incompatible = Plan(CargoFit.Feature.None, 0, null, null);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.AreEqual(Status.Unknown, Plan((CargoFit.Feature)8, 0, null, null).State);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.AreEqual(0, unknown.Cuts.Count);
            Assert.AreEqual(0, incompatible.Cuts.Count);
            Assert.IsNull(incompatible.FirstMissing);
        }
    }
}
