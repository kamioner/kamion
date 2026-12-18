using Game.Gameplay;
using NUnit.Framework;
using Status = Game.Gameplay.FencingPanels.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B5101Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(6, 4, 3, true, 2, 2, 1)]
        [TestCase(6, 4, 4, true, 2, 2, 0)]
        [TestCase(6, 6, 7, false, 2, 3, 0)]
        [TestCase(9, 4, 0, true, 2, 3, 6)]
        public void ExactGrid(int width, int height, int stock, bool rotated, int rows, int columns, int shortage)
        {
            var result = FencingPanels.Plan(width, height, 2, 3, stock, Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.Success));
            var grid = result.Grid.Value;
            Assert.That(grid.Rotated, Is.EqualTo(rotated));
            Assert.That(grid.Rows, Is.EqualTo(rows));
            Assert.That(grid.Columns, Is.EqualTo(columns));
            Assert.That(grid.Required, Is.EqualTo(rows * columns));
            Assert.That(grid.Shortage, Is.EqualTo(shortage));
        }

        [TestCase(5, 4)]
        [TestCase(5, 6)]
        public void RejectsCutsAndMixedOrientations(int width, int height)
        {
            var result = FencingPanels.Plan(width, height, 2, 3, 10, Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.NoLayout));
            Assert.That(result.Grid, Is.Null);
        }

        [TestCase(0, 4, 2, 3, 3)]
        [TestCase(6, -4, 2, 3, 3)]
        [TestCase(6, 4, 0, 3, 3)]
        [TestCase(6, 4, 2, -3, 3)]
        [TestCase(6, 4, 2, 3, -1)]
        public void InvalidInput(int width, int height, int panelWidth, int panelHeight, int stock)
        {
            var result = FencingPanels.Plan(width, height, panelWidth, panelHeight, stock, Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Grid, Is.Null);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        public void CargoRefusal(CargoFit.Feature? declared, Status expected)
        {
            var result = FencingPanels.Plan(6, 4, 2, 3, 3, declared);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Grid, Is.Null);
        }

        [Test]
        public void CountsBeyondInt32()
        {
            var result = FencingPanels.Plan(int.MaxValue, int.MaxValue, 1, 1, 1, Pallets);
            const long count = (long)int.MaxValue * int.MaxValue;
            Assert.That(result.Grid.Value.Required, Is.EqualTo(count));
            Assert.That(result.Grid.Value.Shortage, Is.EqualTo(count - 1));
        }
    }
}
