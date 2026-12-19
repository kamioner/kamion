using NUnit.Framework;
using Game.Gameplay;
using P = Game.Gameplay.CulletPartition;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic capacities and masses in grams.
    public class B7702Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void SwapImprovesTotalAndKeepsRemaindersWithColors()
        {
            var r = P.Solve(Bulk | CargoFit.Feature.Pallets, ("1", 4), ("2", 10), ("A", 12), ("B", 5));
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(P.Status.Loaded, r.State);
            var plan = r.Result.Value;
            Assert.AreEqual(14, plan.TotalG);
            Assert.AreEqual(("1", "B", 4L, 1L), Describe(plan.First));
            Assert.AreEqual(("2", "A", 10L, 2L), Describe(plan.Second));
        }

        static (string, string, long, long) Describe(P.Load load) =>
            (load.ChamberId, load.ColorId, load.TakenG, load.RemainingG);

        [Test]
        public void TieIsOrdinalAcrossPermutationsAndRepeatedCalls()
        {
            var x = ("Z", 5L);
            var y = ("a", 5L);
            var a = ("a", 3L);
            var b = ("Z", 5L);
            var plan = P.Solve(Bulk, x, y, a, b).Result.Value;
            Assert.AreEqual(("Z", "Z", 5L, 0L), Describe(plan.First));
            Assert.AreEqual(("a", "a", 3L, 0L), Describe(plan.Second));
            Assert.AreEqual(plan, P.Solve(Bulk, x, y, a, b).Result.Value);
            Assert.AreEqual(plan, P.Solve(Bulk, x, y, b, a).Result.Value);
            Assert.AreEqual(plan.First, P.Solve(Bulk, y, x, a, b).Result.Value.Second);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(1, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(int? flags, CargoFit.Verdict expected)
        {
            var r = P.Solve((CargoFit.Feature?)flags, default, default, default, default);
            Assert.AreEqual(expected, r.Fit);
            Assert.AreEqual(P.Status.Blocked, r.State);
            Assert.IsNull(r.Result);
        }

        [TestCase(null, 1, "A", 1, P.Status.InvalidData)]
        [TestCase("1", 1, " ", 1, P.Status.InvalidData)]
        [TestCase("2", 1, "A", 1, P.Status.InvalidData)]
        [TestCase("1", 1, "B", 1, P.Status.InvalidData)]
        [TestCase("1", -1, "A", 1, P.Status.InvalidData)]
        [TestCase("1", 1, "A", -1, P.Status.InvalidData)]
        [TestCase("1", 0, "A", 1, P.Status.Infeasible)]
        [TestCase("1", 1, "A", 0, P.Status.Infeasible)]
        public void RejectsWithoutPlan(string chamber, int capacity, string color, int mass, P.Status state)
        {
            var r = P.Solve(Bulk, (chamber, capacity), ("2", 2), (color, mass), ("B", 2));
            Assert.AreEqual(state, r.State);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void ExactLimitAndOverflowOnlyAfterSwap()
        {
            const long max = long.MaxValue;
            var exact = P.Solve(Bulk, ("1", max - 1), ("2", 1), ("B", max), ("A", 1));
            Assert.AreEqual(max, exact.Result.Value.TotalG);
            var overflow = P.Solve(Bulk, ("1", 1), ("2", max), ("A", max), ("B", 1));
            Assert.AreEqual(P.Status.InvalidData, overflow.State);
            Assert.IsNull(overflow.Result);
        }
    }
}
