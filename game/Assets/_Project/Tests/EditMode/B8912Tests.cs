using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageCrateNest;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate dimensions and quantities.
    public class B8912Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByOrdinalIdAndFillsEarlierStacksFirst()
        {
            var types = new[] { ("a", 100L, 50L), ("Z", 120L, 30L) };
            var batches = new[] { ("a", 2L), ("Z", 6L), ("a", 3L) };
            var result = Calculate(Pallets, 200, types, batches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(2, result.Plan.Count);
            Assert.AreEqual("Z", result.Plan[0].TypeId);
            Assert.AreEqual(2, result.Plan[0].StackCount);
            Assert.AreEqual(180, result.Plan[0].LastHeightMm);
            Assert.AreEqual("a", result.Plan[1].TypeId);
            Assert.AreEqual(2, result.Plan[1].StackCount);
            Assert.AreEqual(150, result.Plan[1].LastHeightMm);
            CollectionAssert.AreEqual(result.Plan, Calculate(Pallets, 200, types, batches).Plan);
            CollectionAssert.AreEqual(new[] { ("a", 2L), ("Z", 6L), ("a", 3L) }, batches);
            CollectionAssert.AreEqual(new[] { ("a", 100L, 50L), ("Z", 120L, 30L) }, types);
        }

        [Test]
        public void OversizeFirstCrateRejectsEntirePlan()
        {
            var result = Calculate(Pallets, 200, new[] { ("A", 200L, 1L), ("B", 201L, 1L) },
                new[] { ("A", 1L), ("B", 1L) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void ChecksVehicleBeforeData()
        {
            var unknown = Calculate(null, 0, null, null);
            var incompatible = Calculate(CargoFit.Feature.None, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(unknown.Plan);
            Assert.IsNull(incompatible.Plan);
        }

        [TestCase("A", 0, 1, 1, 200)]
        [TestCase("A", 1, 0, 1, 200)]
        [TestCase("A", 1, 1, -1, 200)]
        [TestCase("A", 1, 1, 1, 0)]
        [TestCase("a", 1, 1, 1, 200)]
        public void RejectsInvalidInput(string id, long first, long step, long count, long limit)
        {
            var result = Calculate(Pallets, limit, new[] { ("A", first, step) }, new[] { (id, count) });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void ChecksDuplicatesAndInt64Boundary()
        {
            var type = ("A", 1L, 1L);
            var batch = ("A", long.MaxValue);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 1, new[] { type, type }, new[] { batch }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, 1, new[] { type }, new[] { batch, ("A", 1L) }).Status);
            var full = Calculate(Pallets, long.MaxValue, new[] { type }, new[] { batch }).Plan[0];
            Assert.AreEqual(1, full.StackCount);
            Assert.AreEqual(long.MaxValue, full.LastHeightMm);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 1, new[] { type }, new[] { batch }).Plan[0].StackCount);
        }
    }
}
