using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetBorder;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4904Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UnionAndIndependentRoundingAreRepeatable()
        {
            var doors = new[] { new Opening("c", 2000, 2500), new Opening("b", 1000, 2000),
                new Opening("a", 500, 1400), new Opening("d", 600, 800) };
            var walls = new[] { new Wall("a", 3000, doors), new Wall("Z", 2000) };
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, walls, 1000, 4);
                Assert.That(result.Status, Is.EqualTo(Status.Ready));
                Assert.That(result.Plan.TotalPieces, Is.EqualTo(4));
                Assert.That(result.Plan.Walls[0].Id, Is.EqualTo("Z"));
                Assert.That(result.Plan.Walls[0].Segments[0].Pieces, Is.EqualTo(2));
                var wall = result.Plan.Walls[1];
                Assert.That(wall.NetMm, Is.EqualTo(1000));
                Assert.That(wall.Segments.Count, Is.EqualTo(2));
                var left = wall.Segments[0];
                var right = wall.Segments[1];
                Assert.That((left.FromMm, left.ToMm, left.Pieces), Is.EqualTo((0L, 500L, 1L)));
                Assert.That((right.FromMm, right.ToMm, right.Pieces), Is.EqualTo((2500L, 3000L, 1L)));
            }
            Assert.That(doors[0].Id, Is.EqualTo("c"));
            Assert.That(walls[0].Id, Is.EqualTo("a"));
        }

        [Test]
        public void FullOpeningLeavesNoSegments()
        {
            var result = Calculate(Pallets, new[] { new Wall("w", 10, new Opening("x", 0, 10)) }, 2, 0);
            Assert.That(result.Plan.TotalPieces, Is.Zero);
            Assert.That(result.Plan.Walls[0].NetMm, Is.Zero);
            Assert.That(result.Plan.Walls[0].Segments, Is.Empty);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            Reject(Calculate(null, null, 0), Status.Unknown);
            Reject(Calculate((CargoFit.Feature)128, null, 0), Status.Unknown);
            Reject(Calculate(CargoFit.Feature.None, null, 0), Status.Incompatible);
        }

        [Test]
        public void ShortStockReturnsNoPartialPlan()
        {
            Reject(Calculate(Pallets, new[] { new Wall("w", 1001) }, 1000, 1), Status.InsufficientStock);
        }

        [TestCase(-1, 1)]
        [TestCase(9, 11)]
        [TestCase(11, 12)]
        [TestCase(5, 5)]
        [TestCase(5, 4)]
        public void RejectsBadRange(int from, int to)
        {
            Reject(Calculate(Pallets, new[] { new Wall("w", 10, new Opening("d", from, to)) }, 1));
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var wall = new Wall("w", 10);
            var door = new Opening("d", 1, 2);
            Reject(Calculate(Pallets, null, 1));
            Reject(Calculate(Pallets, new Wall[0], 1));
            Reject(Calculate(Pallets, new[] { wall, wall }, 1));
            Reject(Calculate(Pallets, new[] { new Wall(null, 10) }, 1));
            Reject(Calculate(Pallets, new[] { new Wall("w", 0) }, 1));
            Reject(Calculate(Pallets, new[] { new Wall("w", 10, null) }, 1));
            Reject(Calculate(Pallets, new[] { new Wall("w", 10, door, door) }, 1));
            Reject(Calculate(Pallets, new[] { new Wall("w", 10, new Opening(" ", 0, 1)) }, 1));
            Reject(Calculate(Pallets, new[] { wall }, 0));
            Reject(Calculate(Pallets, new[] { wall }, 1, -1));
        }

        [Test]
        public void CeilingAvoidsOverflowAndTotalIsChecked()
        {
            var max = new Wall("max", long.MaxValue);
            Assert.That(Calculate(Pallets, new[] { max }, 2).Plan.TotalPieces, Is.EqualTo(long.MaxValue / 2 + 1));
            Reject(Calculate(Pallets, new[] { max, new Wall("extra", 1) }, 1));
        }

        private static void Reject((Status Status, Plan Plan) result, Status expected = Status.InvalidData)
        {
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Plan, Is.Null);
        }
    }
}
