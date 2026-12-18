using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakPaddles;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: przykładowe długości w mm.
    public class B4702Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void NestedRangeAndClosedEndpoints()
        {
            var people = new[] { new Participant("A", 1900, 2300), new Participant("B", 2100, 2150) };
            var stock = new[] { new Paddle("L", 2300), new Paddle("S", 2100) };
            var result = Assign(Pallets | CargoFit.Feature.LooseBulk, people, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Plan.Pairs.Count);
            Assert.AreEqual(("B", "S"), result.Plan.Pairs[0]);
            Assert.AreEqual(("A", "L"), result.Plan.Pairs[1]);
            Assert.AreEqual(0, result.Plan.Unassigned.Count);
            Assert.AreEqual("L", stock[0].Id);
            Assert.AreEqual("A", people[0].Id);
        }

        [Test]
        public void EqualLengthsUseDistinctIdsInOrdinalOrder()
        {
            var people = new[] { new Participant("a", 2200, 2200), new Participant("Z", 2200, 2200),
                new Participant("A", 2200, 2200) };
            var stock = new[] { new Paddle("b", 2200), new Paddle("Y", 2200) };
            var plan = Assign(Pallets, people, stock).Plan;
            Assert.AreEqual(2, plan.Pairs.Count);
            Assert.AreEqual(("A", "Y"), plan.Pairs[0]);
            Assert.AreEqual(("Z", "b"), plan.Pairs[1]);
            Assert.AreEqual(1, plan.Unassigned.Count);
            Assert.AreEqual("a", plan.Unassigned[0]);
        }

        [Test]
        public void ShortageIncludesExpiredWaitingAndFutureRanges()
        {
            var people = new[] { new Participant("z", 2000, 2099), new Participant("B", 2101, 2200),
                new Participant("A", 2000, 2300), new Participant("C", 2100, 2100) };
            var plan = Assign(Pallets, people, new[] { new Paddle("P", 2100) }).Plan;
            Assert.AreEqual(1, plan.Pairs.Count);
            Assert.AreEqual(("C", "P"), plan.Pairs[0]);
            Assert.AreEqual(3, plan.Unassigned.Count);
            Assert.AreEqual("A", plan.Unassigned[0]);
            Assert.AreEqual("B", plan.Unassigned[1]);
            Assert.AreEqual("z", plan.Unassigned[2]);
            Assert.AreEqual("z", people[0].Id);
        }

        [Test]
        public void EmptyStockAndExtremeLength()
        {
            var people = new[] { new Participant("A", int.MaxValue, int.MaxValue) };
            var stock = new[] { new Paddle("P", 1), new Paddle("Q", int.MaxValue) };
            Assert.AreEqual(("A", "Q"), Assign(Pallets, people, stock).Plan.Pairs[0]);
            Assert.AreEqual("A", Assign(Pallets, people, Array.Empty<Paddle>()).Plan.Unassigned[0]);
            Assert.AreEqual(0, Assign(Pallets, Array.Empty<Participant>(), stock).Plan.Pairs.Count);
        }

        [Test]
        public void BlockedCoursesSkipInput()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Assign(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void InvalidDefinitionsAreRejectedEvenWithoutMatches()
        {
            var people = Array.Empty<Participant>();
            var stock = Array.Empty<Paddle>();
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, stock));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, people, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Participant(" ", 1, 2) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { new Paddle("", 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets,
                new[] { new Participant("X", 1, 2), new Participant("X", 3, 4) }, stock));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people,
                new[] { new Paddle("X", 1), new Paddle("X", 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets,
                new[] { new Participant("X", 2, 1) }, stock));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets,
                new[] { new Participant("X", 0, 1) }, stock));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, people,
                new[] { new Paddle("X", int.MinValue) }));
        }
    }
}
