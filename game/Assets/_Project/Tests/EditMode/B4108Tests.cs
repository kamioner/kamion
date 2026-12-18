using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyLabels;

namespace Game.Tests.EditMode
{
    public class B4108Tests
    {
        // WORKING_VALUE — dane przykładowe jednej partii.
        private static readonly Label Batch = new Label("lipa", 2025, 400);
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OpenByRemainingThenOrdinalBeforeFullByOrdinal()
        {
            var rolls = new[]
            {
                new Roll("B", Batch, 1, 1), new Roll("a", Batch, 2, 5),
                new Roll("z", Batch, 1, 8), new Roll("A", Batch, 4, 4),
                new Roll("Z", Batch, 2, 3)
            };
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, Batch, 10, rolls);
            Assert.AreEqual(Status.Complete, result.Status);
            Assert.AreEqual(0, result.Shortfall);
            Assert.AreEqual(5, result.Draws.Count);
            Assert.AreEqual("z", result.Draws[0].RollId);
            Assert.AreEqual("Z", result.Draws[1].RollId);
            Assert.AreEqual("a", result.Draws[2].RollId);
            Assert.AreEqual("A", result.Draws[3].RollId);
            Assert.AreEqual("B", result.Draws[4].RollId);
            Assert.AreEqual("B", rolls[0].Id);
            Assert.AreEqual(1, rolls[2].Remaining);
        }

        [Test]
        public void OnlyExactMatchesContributeToPartialSupply()
        {
            var result = Plan(Pallets, Batch, 7, new[]
            {
                new Roll("V", new Label("gryka", 2025, 400), 8, 8),
                new Roll("Y", new Label("lipa", 2024, 400), 8, 8),
                new Roll("G", new Label("lipa", 2025, 500), 8, 8),
                new Roll("E", Batch, 0, 9), new Roll("R", Batch, 3, 5)
            });
            Assert.AreEqual(Status.Shortage, result.Status);
            Assert.AreEqual(4, result.Shortfall);
            Assert.AreEqual(1, result.Draws.Count);
            Assert.AreEqual("R", result.Draws[0].RollId);
            Assert.AreEqual(3, result.Draws[0].Count);
        }

        [Test]
        public void LargeStockStopsAtLastRequiredLabel()
        {
            var result = Plan(Pallets, Batch, int.MaxValue, new[]
            {
                new Roll("R", Batch, int.MaxValue - 1, int.MaxValue),
                new Roll("A", Batch, int.MaxValue, int.MaxValue),
                new Roll("B", Batch, 2, 2)
            });
            Assert.AreEqual(0, result.Shortfall);
            Assert.AreEqual(2, result.Draws.Count);
            Assert.AreEqual(int.MaxValue - 1, result.Draws[0].Count);
            Assert.AreEqual(1, result.Draws[1].Count);
        }

        [Test]
        public void EmptyInventoryAndZeroDemand()
        {
            var empty = Plan(Pallets, Batch, 3, new Roll[0]);
            Assert.AreEqual(Status.Shortage, empty.Status);
            Assert.AreEqual(3, empty.Shortfall);
            Assert.AreEqual(0, empty.Draws.Count);
            var zero = Plan(Pallets, Batch, 0, new[] { new Roll("R", Batch, 2, 2) });
            Assert.AreEqual(Status.Complete, zero.Status);
            Assert.AreEqual(0, zero.Draws.Count);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Plan(null, default, -1, null);
            Assert.AreEqual(Status.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.Shortfall);
            Assert.AreEqual(0, unknown.Draws.Count);
            var blocked = Plan(CargoFit.Feature.None, default, -1, null);
            Assert.AreEqual(Status.Incompatible, blocked.Status);
            Assert.AreEqual(null, blocked.Shortfall);
            Assert.AreEqual(0, blocked.Draws.Count);
        }

        [Test]
        public void InvalidBatchOrInventory()
        {
            var empty = new Roll[0];
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, Batch, 1, null).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, Batch, -1, empty).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new Label(" ", 2025, 1), 1, empty).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new Label("x", 0, 1), 1, empty).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new Label("x", 10000, 1), 1, empty).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, new Label("x", 2025, 0), 1, empty).Status);
        }

        [Test]
        public void ValidateEvenUnusedRollsBeforeDrawing()
        {
            foreach (var invalid in new[]
            {
                new Roll(" ", Batch, 1, 2), new Roll(null, Batch, 1, 2),
                new Roll("R", new Label("gryka", 2025, 400), 1, 1),
                new Roll("X", default, 1, 1), new Roll("X", Batch, -1, 2),
                new Roll("X", Batch, 3, 2), new Roll("X", Batch, 0, 0)
            })
            {
                var result = Plan(Pallets, Batch, 1, new[] { new Roll("R", Batch, 1, 1), invalid });
                Assert.AreEqual(Status.InvalidData, result.Status);
                Assert.AreEqual(null, result.Shortfall);
                Assert.AreEqual(0, result.Draws.Count);
            }
        }
    }
}
