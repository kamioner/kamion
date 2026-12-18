using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IceCreamLoadDepth;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixtures.
    public class B3106Tests
    {
        const F Both = F.Pallets | F.Refrigeration;

        [Test]
        public void DeclarationBeforeValidation()
        {
            Assert.AreEqual(Status.Unknown, PlanLoad(null, null, 0, -1).State);
            Assert.AreEqual(Status.Unknown, PlanLoad((F)8, null, 0, -1).State);
            foreach (var feature in new[] { F.None, F.Pallets, F.Refrigeration })
            {
                var r = PlanLoad(feature, null, 0, -1);
                Assert.AreEqual(Status.Incompatible, r.State);
                Assert.AreEqual(0, r.Plan.Count);
            }
        }

        [Test]
        public void SeparatePartialRows()
        {
            var r = PlanLoad(Both, new[] { ("B", 2, 1), ("A", 1, 1) }, 3, 1);
            Assert.AreEqual(Status.NoSolution, r.State);
            Assert.AreEqual(1L, r.MissingRows);
            Assert.AreEqual(2, r.Plan.Count);
            Assert.AreEqual(1L, r.Plan[0].FirstRow);
            Assert.AreEqual(2L, r.Plan[1].FirstRow);
        }

        [Test]
        public void ExactPlanFromDoors()
        {
            var input = new[] { ("C", 2, 2), ("a", 1, 4), ("Z", 1, 2), ("D", 3, 0) };
            var r = PlanLoad(Both, input, 3, 3);
            Assert.AreEqual(Status.Success, r.State);
            Assert.AreEqual(0L, r.MissingRows);
            Assert.AreEqual(3, r.Plan.Count);
            var expected = new[] { ("Z", 1, 2, 1L, 1, 1L), ("a", 1, 4, 1L, 3, 2L), ("C", 2, 2, 3L, 1, 3L) };
            for (int i = 0; i < expected.Length; i++)
            {
                var p = r.Plan[i];
                Assert.AreEqual(expected[i], (p.Id, p.Stop, p.Pallets, p.FirstRow, p.FirstSlot, p.LastRow));
            }
            Assert.AreEqual(("C", 2, 2), input[0]);
        }

        [Test]
        public void InvalidInputs()
        {
            var valid = new[] { ("A", 1, 1) };
            Assert.AreEqual(Status.InvalidInput, PlanLoad(Both, null, 1, 1).State);
            Assert.AreEqual(Status.InvalidInput, PlanLoad(Both, valid, 0, 1).State);
            Assert.AreEqual(Status.InvalidInput, PlanLoad(Both, valid, 1, -1).State);
            foreach (var bad in new[] { (" ", 1, 1), ("A", 2, 1), ("B", -1, 1), ("B", 1, -1) })
                Assert.AreEqual(Status.InvalidInput, PlanLoad(Both, new[] { valid[0], bad }, 1, 1).State);
        }

        [Test]
        public void WideCounts()
        {
            var input = new[] { ("A", 1, int.MaxValue), ("B", 1, int.MaxValue) };
            Assert.AreEqual(2L * int.MaxValue, PlanLoad(Both, input, 1, 0).MissingRows);
            Assert.AreEqual(3L, PlanLoad(Both, input, int.MaxValue - 1, 0).MissingRows);
        }
    }
}
