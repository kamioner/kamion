using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakShuttle;

namespace Game.Tests.EditMode
{
    // Dane scenariuszy WORKING_VALUE.
    public class B4709Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void BestNetProfitByPickupAcrossMidnight()
        {
            var trips = new[]
            {
                new Detour("late", 5, 6, 10, 900, 0),
                new Detour("expensive", 4, 5, 6, 800, 750),
                new Detour("exact", 5, 5, 10, 300, 100)
            };
            var result = Evaluate(Pallets, 1430, 1450, trips);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            var plan = result.Plan;
            Assert.AreEqual(3, plan.Options.Count);
            Assert.AreEqual("late", trips[0].Id);
            Assert.AreEqual("late", plan.Options[0].Id);
            Assert.AreEqual(-1L, plan.Options[0].SlackMinutes);
            Assert.IsFalse(plan.Options[0].Feasible);
            Assert.AreEqual(5L, plan.Options[1].SlackMinutes);
            Assert.AreEqual(50L, plan.Options[1].ProfitGrosz);
            var chosen = plan.Selected.Value;
            Assert.AreEqual("exact", chosen.Id);
            Assert.AreEqual(1450L, chosen.ReturnMinute);
            Assert.AreEqual(0L, chosen.SlackMinutes);
            Assert.AreEqual(200L, chosen.ProfitGrosz);
        }

        [Test]
        public void WaitWithoutPositiveFeasibleProfit()
        {
            var plan = Evaluate(Pallets, 0, 3, new[]
            {
                new Detour("zero", 1, 1, 1, 10, 10),
                new Detour("loss", 1, 1, 1, 0, long.MaxValue),
                new Detour("late", 1, 2, 1, 1, 0)
            }).Plan;
            Assert.IsTrue(plan.Wait);
            Assert.IsTrue(plan.Options[0].Feasible);
            Assert.AreEqual(0L, plan.Options[0].ProfitGrosz);
            Assert.AreEqual(-long.MaxValue, plan.Options[1].ProfitGrosz);
            Assert.IsTrue(Evaluate(Pallets, 1, 1, Array.Empty<Detour>()).Plan.Wait);
        }

        [Test]
        public void TieUsesOrdinalIdInBothOrders()
        {
            var a = new Detour("a", 0, 0, 0, 1, 0);
            var z = new Detour("Z", 1, 1, 1, 2, 1);
            Assert.AreEqual("Z", Evaluate(Pallets, 0, 3, new[] { a, z }).Plan.Selected.Value.Id);
            Assert.AreEqual("Z", Evaluate(Pallets, 0, 3, new[] { z, a }).Plan.Selected.Value.Id);
        }

        [Test]
        public void MissingOrIncompatibleDeclarationSkipsPlanning()
        {
            var unknown = Evaluate(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
            var incompatible = Evaluate(CargoFit.Feature.None, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var trip = new Detour("x", 1, 1, 1, 2, 1);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 0, 1, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, 1, new[] { trip, trip }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, 1, new Detour[1]));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, 1, new[] { new Detour(" ", 1, 1, 1, 1, 1) }));
        }

        [Test]
        public void InvalidRangesAndOverflow()
        {
            var trips = new[] { new Detour("x", 1, 1, 1, 2, 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, -1, 1, trips));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 2, 1, trips));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, long.MaxValue - 2, long.MaxValue, trips));
            foreach (var bad in new[]
            {
                new Detour("x", -1, 0, 0, 0, 0),
                new Detour("x", 0, -1, 0, 0, 0),
                new Detour("x", 0, 0, -1, 0, 0),
                new Detour("x", 0, 0, 0, -1, 0),
                new Detour("x", 0, 0, 0, 0, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 0, 1, new[] { bad }));
        }
    }
}
