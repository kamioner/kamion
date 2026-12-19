using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballGoalNets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjne szerokości w mm.
    public class B9903Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersGoalsAndReportsShortages()
        {
            var result = Assign(Pallets, new[] { ("d", 1800L), ("c", 1600L), ("a", 900L), ("b", 1200L) },
                new[] { ("large", 1500L, 1900L), ("old", 500L, 800L), ("small", 1200L, 1200L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("b", "small"), ("c", "large") }, result.Assignment.Pairs);
            CollectionAssert.AreEqual(new[] { "a", "d" }, result.Assignment.MissingGoalIds);
        }

        [Test]
        public void SavesUniversalNetForWiderGoal()
        {
            var result = Assign(Pallets, new[] { ("wide", 1800L), ("narrow", 1200L) },
                new[] { ("all", 1200L, 1800L), ("special", 1000L, 1200L) }).Assignment;
            CollectionAssert.AreEqual(new[] { ("narrow", "special"), ("wide", "all") }, result.Pairs);
            Assert.IsEmpty(result.MissingGoalIds);
        }

        [Test]
        public void BreaksTiesOrdinallyWithoutMutatingInputs()
        {
            var goals = new[] { ("a", long.MaxValue), ("Z", long.MaxValue) };
            var nets = new[] { ("x", 1L, long.MaxValue), ("X", 2L, long.MaxValue) };
            var beforeGoals = goals.Clone();
            var beforeNets = nets.Clone();
            for (int i = 0; i < 2; i++)
                CollectionAssert.AreEqual(new[] { ("Z", "X"), ("a", "x") }, Assign(Pallets, goals, nets).Assignment.Pairs);
            CollectionAssert.AreEqual((Array)beforeGoals, goals);
            CollectionAssert.AreEqual((Array)beforeNets, nets);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var goals = new[] { ("g", 1L) };
            var nets = new[] { ("n", 1L, 2L) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, nets));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, goals, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { (" ", 1L) }, nets));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { ("g", 0L) }, nets));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { goals[0], goals[0] }, nets));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, goals, new[] { ("", 1L, 2L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, goals, new[] { ("n", 0L, 2L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, goals, new[] { ("n", 2L, 1L) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, goals, new[] { nets[0], nets[0] }));
        }

        [Test]
        public void ChecksPalletsBeforeValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Assignment);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Assignment);
        }
    }
}
