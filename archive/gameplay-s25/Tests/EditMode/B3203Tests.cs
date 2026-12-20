using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageTourCrates;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic costume counts and masses in whole kg.
    public class B3203Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ChecksPalletsBeforeReadingGroups()
        {
            var unknown = Plan(null, null);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.AreEqual(0, unknown.Groups.Count);
            var missing = Plan(CargoFit.Feature.None, null);
            Assert.AreEqual(Status.Incompatible, missing.State);
            Assert.AreEqual(0, missing.Groups.Count);
        }

        [Test]
        public void AppliesBothLimitsAndKeepsFullLastCrate()
        {
            var input = new[] {
                new Group("b", 7, 1, 3, 12, 2),
                new Group("A", 8, 2, 9, 12, 3),
                new Group("c", 2, 1, 3, 12, 2)
            };
            var result = Plan(Pallets, input);
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(6L, result.TotalCrates);
            Assert.AreEqual(3, result.Groups.Count);
            Assert.AreEqual("b", input[0].Id);
            var a = result.Groups[0];
            var b = result.Groups[1];
            var c = result.Groups[2];
            Assert.AreEqual(("A", 4L, 2L, 4L), (a.Id, a.Capacity, a.Crates, a.LastLoad));
            Assert.AreEqual(("b", 3L, 3L, 1L), (b.Id, b.Capacity, b.Crates, b.LastLoad));
            Assert.AreEqual(("c", 3L, 1L, 2L), (c.Id, c.Capacity, c.Crates, c.LastLoad));
        }

        [Test]
        public void RejectsMalformedData()
        {
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, null).State);
            var valid = new Group("A", 1, 1, 1, 1, 0);
            foreach (var bad in new[] {
                valid, new Group(" ", 1, 1, 1, 1, 0), new Group("B", -1, 1, 1, 1, 0),
                new Group("B", 1, 0, 1, 1, 0), new Group("B", 1, 1, -1, 1, 0),
                new Group("B", 1, 1, 1, -1, 0), new Group("B", 1, 1, 1, 1, -1)
            })
                Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { valid, bad }).State);
        }

        [Test]
        public void NoPartialPlanWhenOneCostumeIsTooHeavy()
        {
            var result = Plan(Pallets, new[] {
                new Group("A", 1, 1, 1, 1, 0), new Group("B", 1, 4, 8, 5, 2)
            });
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.AreEqual(0L, result.TotalCrates);
            Assert.AreEqual(0, result.Groups.Count);
            var empty = Plan(Pallets, new[] { new Group("B", 0, 4, 8, 5, 2) });
            Assert.AreEqual(Status.Success, empty.State);
            Assert.AreEqual(0L, empty.TotalCrates);
            Assert.AreEqual(0L, empty.Groups[0].LastLoad);
        }

        [Test]
        public void AllowsMaximumAndRejectsOverflow()
        {
            var full = new Group("A", long.MaxValue, 1, 1, 1, 0);
            Assert.AreEqual(long.MaxValue, Plan(Pallets, new[] { full }).TotalCrates);
            var extra = new Group("B", 1, 1, 1, 1, 0);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new[] { full, extra }).State);
            var pairs = new Group("C", long.MaxValue, 1, 2, 2, 0);
            Assert.AreEqual(long.MaxValue / 2 + 1, Plan(Pallets, new[] { pairs }).TotalCrates);
        }
    }
}
