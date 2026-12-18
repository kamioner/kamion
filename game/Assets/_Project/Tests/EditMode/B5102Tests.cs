using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FencingBoards;

namespace Game.Tests.EditMode
{
    // B-5102 · wymiary przykładowe WORKING_VALUE, w mm.
    public class B5102Tests
    {
        private static Result Plan(params Side[] sides) =>
            Check(CargoFit.Feature.Pallets, 2, sides).Layout.Value;

        [Test]
        public void CenteredGateLeavesFourBoards()
        {
            var result = Plan(new Side("A", 10, new Opening("G", 4, 6)));
            Assert.AreEqual(Status.Fits, result.State);
            Assert.AreEqual(4L, result.BoardCount);
            Assert.IsNull(result.FirstBadSegment);
        }

        [TestCase(5, 7, 0, 5)]
        [TestCase(3, 5, 0, 3)]
        [TestCase(4, 7, 7, 10)]
        public void ReportsFirstBadSegment(int from, int to, int start, int end)
        {
            var result = Plan(new Side("Z", 10, new Opening("G", from, to)), new Side("A", 3));
            Assert.AreEqual(Status.NoSolution, result.State);
            Assert.IsNull(result.BoardCount);
            Assert.AreEqual(("Z", start, end), result.FirstBadSegment.Value);
        }

        [Test]
        public void OddSidesCannotShareOneBoard()
        {
            Assert.AreEqual(("A", 0, 3), Plan(new Side("A", 3), new Side("B", 3)).FirstBadSegment.Value);
        }

        [Test]
        public void TouchingGatesAtEdgesPreserveInput()
        {
            var gates = new[] { new Opening("z", 4, 10), new Opening("a", 0, 4) };
            var result = Plan(new Side("A", 10, gates), new Side("B", 6));
            Assert.AreEqual(3L, result.BoardCount);
            Assert.AreEqual("z", gates[0].Id);
        }

        [Test]
        public void MiddleGapIsChecked()
        {
            var result = Plan(new Side("A", 10, new Opening("b", 7, 8), new Opening("a", 2, 4)));
            Assert.AreEqual(("A", 4, 7), result.FirstBadSegment.Value);
        }

        [TestCase(-1, 2)]
        [TestCase(4, 4)]
        [TestCase(5, 4)]
        [TestCase(0, 11)]
        public void RejectsBadBounds(int from, int to)
        {
            Assert.AreEqual(Status.InvalidData, Plan(new Side("A", 10, new Opening("G", from, to))).State);
        }

        [Test]
        public void OverlapOverridesEarlierMismatch()
        {
            var result = Plan(new Side("A", 3), new Side("B", 10,
                new Opening("a", 2, 6), new Opening("b", 4, 8)));
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.FirstBadSegment);
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            Assert.AreEqual(Status.InvalidData, Plan(new Side("A", 2), new Side("A", 4)).State);
            var gate = new Opening("g", 0, 2);
            Assert.AreEqual(Status.InvalidData, Plan(new Side("A", 2, gate), new Side("B", 4, gate)).State);
        }

        [Test]
        public void RejectsMissingOrNonPositiveData()
        {
            Assert.AreEqual(Status.InvalidData, Plan().State);
            Assert.AreEqual(Status.InvalidData, Plan(new Side(" ", 2)).State);
            Assert.AreEqual(Status.InvalidData, Plan(new Side("A", 0)).State);
            Assert.AreEqual(Status.InvalidData, Plan(new Side("A", 2, null)).State);
            Assert.AreEqual(Status.InvalidData, Check(CargoFit.Feature.Pallets, 0,
                new[] { new Side("A", 2) }).Layout.Value.State);
        }

        [Test]
        public void CountExceedsIntRange()
        {
            var sides = new[] { new Side("A", int.MaxValue), new Side("a", int.MaxValue) };
            Assert.AreEqual(2L * int.MaxValue, Check(CargoFit.Feature.Pallets, 1, sides).Layout.Value.BoardCount);
        }

        [Test]
        public void UnknownDeclarationHasNoLayout()
        {
            var result = Check(null, 2, new[] { new Side("A", 10) });
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Cargo);
            Assert.IsNull(result.Layout);
        }

        [Test]
        public void MissingPalletsHasNoLayout()
        {
            var result = Check(CargoFit.Feature.None, 2, new[] { new Side("A", 10) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Cargo);
            Assert.IsNull(result.Layout);
        }
    }
}
