using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.ChillSetpointGrid.Status;

namespace Game.Tests.EditMode
{
    public class B1702Tests
    {
        // WORKING_VALUE, tenths of a degree Celsius.
        const F Cold = F.Refrigeration;

        static void Check(F? declared, int min, int max, int current, int[] grid,
            S status, int? selected = null, long? delta = null)
        {
            var snapshot = grid?.Clone();
            var result = ChillSetpointGrid.Choose(declared, min, max, current, grid);
            Assert.AreEqual(status, result.Outcome);
            Assert.AreEqual(selected, result.Setpoint);
            Assert.AreEqual(delta, result.Delta);
            Assert.AreEqual(snapshot, grid);
        }

        [Test]
        public void ChecksDeclarationBeforeGrid()
        {
            var grid = new[] { -10, -20, -20, 0 };
            Check(null, -20, -10, -15, grid, S.Unknown);
            Check(F.None, -20, -10, -15, grid, S.Incompatible);
            Check(null, 1, 0, 0, null, S.Unknown);
            Check(F.None, 1, 0, 0, null, S.Incompatible);
            Check((F)10, 0, 0, 0, new[] { 0 }, S.Unknown);
        }

        [Test]
        public void IncludesEndpointsAndBreaksTiesDownward()
        {
            Check(Cold, -20, -10, -15, new[] { -10, -20, -20, 0 }, S.Selected, -20, -5);
            Check(Cold, -20, -10, -15, new[] { -20, -10 }, S.Selected, -20, -5);
            Check(Cold, -20, -10, -11, new[] { -20, -10 }, S.Selected, -10, 1);
            Check(Cold, 0, 0, 0, new[] { 0 }, S.Selected, 0, 0);
        }

        [Test]
        public void DistinguishesEmptyIntersectionFromInvalidInput()
        {
            Check(Cold, -20, -10, -15, new[] { -21, -9 }, S.NoOption);
            Check(Cold, 0, 1, 1, System.Array.Empty<int>(), S.NoOption);
            Check(Cold, 1, 0, 0, new[] { 0 }, S.InvalidInput);
            Check(Cold, 0, 1, 0, null, S.InvalidInput);
        }

        [Test]
        public void WidensBeforeSubtracting()
        {
            Check(Cold | F.Pallets, int.MinValue, int.MaxValue, int.MinValue,
                new[] { int.MaxValue }, S.Selected, int.MaxValue, 4294967295L);
            Check(Cold, int.MinValue, int.MaxValue, int.MaxValue,
                new[] { int.MinValue }, S.Selected, int.MinValue, -4294967295L);
        }
    }
}
