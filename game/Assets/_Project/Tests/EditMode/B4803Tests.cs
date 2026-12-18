using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandleGrid;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // B-4803: WORKING_VALUE dimensions in mm.
    public class B4803Tests
    {
        private static Insert Grid(string id, params (int, int)[] damaged)
            => new Insert(id, 40, 60, 2, 2, damaged);

        [Test]
        public void QuarterTurnWinsAndLastCellIsExcluded()
        {
            var damage = new[] { (1, 1) };
            var input = new[] {
                new Insert("A", 60, 40, 1, 2, new (int, int)[0]),
                Grid("B", damage),
                new Insert("C", 39, 60, 5, 5, new (int, int)[0])
            };
            var result = Choose(Feature.Pallets | Feature.Refrigeration, 60, 40, input);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("B", result.Best.Id);
            Assert.IsTrue(result.Best.Rotated);
            Assert.AreEqual(3, result.Best.Count);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, input.Select(x => x.Id));
            Assert.AreEqual((1, 1), damage[0]);
            damage[0] = (0, 0);
            CollectionAssert.AreEqual(new[] { (0, 0), (0, 1), (1, 0) }, result.Best.Cells());
        }

        [Test]
        public void OrdinalTieAndBothOrientationsFit()
        {
            var best = Choose(Feature.Pallets, 30, 40, new[] { Grid("a"), Grid("Z") }).Best;
            Assert.AreEqual("Z", best.Id);
            Assert.IsFalse(best.Rotated);
            Assert.AreEqual((1, 1), best.Cells().Last());
        }

        [Test]
        public void NoUsableCells()
        {
            var full = Grid("A", (0, 0), (1, 0), (0, 1), (1, 1));
            var result = Choose(Feature.Pallets, 40, 60, new[] { full });
            Assert.AreEqual(Outcome.NoFit, result.Status);
            Assert.IsNull(result.Best);
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, 41, 60, new[] { Grid("B") }).Status);
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, 40, 60, new Insert[0]).Status);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            CheckGate(null, Verdict.Unknown);
            CheckGate((Feature)128, Verdict.Unknown);
            CheckGate(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckGate(Feature? declared, Verdict expected)
        {
            var result = Choose(declared, 0, 0, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void RejectsMalformedInputsEvenAfterValidCandidate()
        {
            var empty = new (int, int)[0];
            foreach (var bad in new Insert[] {
                null, Grid(" "), Grid("A"), Grid("B", (-1, 0)), Grid("B", (2, 0)),
                Grid("B", (0, 2)), Grid("B", (1, 1), (1, 1)),
                new Insert("B", 1, 1, 1, 1, null),
                new Insert("B", 0, 1, 1, 1, empty),
                new Insert("B", 1, 1, 0, 1, empty),
                new Insert("B", 1, 1, int.MaxValue, 2, empty)
            })
            {
                var result = Choose(Feature.Pallets, 40, 60, new[] { Grid("A"), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Best);
            }
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, 1, 1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, 0, 1, new[] { Grid("A") }).Status);
        }

        [Test]
        public void LargestRepresentableGridStreamsCoordinates()
        {
            var grid = new Insert("A", 40, 60, 1, int.MaxValue, new[] { (0, 0) });
            var best = Choose(Feature.Pallets, 40, 60, new[] { grid }).Best;
            Assert.AreEqual(int.MaxValue - 1, best.Count);
            Assert.AreEqual((0, 1), best.Cells().First());
        }
    }
}
