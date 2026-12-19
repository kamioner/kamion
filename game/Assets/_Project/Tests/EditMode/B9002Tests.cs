using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GlazingRackDepth;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional game fixtures in mm.
    public class B9002Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CompatibleLoadsOnlyPrefixAndPreservesInput()
        {
            var panes = new[] { new Pane("Z", 8), new Pane("A", 6), new Pane("B", 5), new Pane("C", 1) };
            var original = (Pane[])panes.Clone();
            var result = Calculate(20, 2, panes, Pallets);
            Assert.AreEqual(Status.Fit, result.Status);
            Assert.AreEqual((2, 4), result.Plan);
            Assert.AreEqual(result, Calculate(20, 2, panes, Pallets));
            CollectionAssert.AreEqual(original, panes);
        }

        [Test]
        public void SinglePaneUsesEntireDepth()
        {
            Assert.AreEqual((Status.Fit, ((int, int)?)(1, 0)),
                Calculate(8, 3, new[] { new Pane("A", 8) }, Pallets));
        }

        [Test]
        public void SpacerCannotOverflowIntoFreeSpace()
        {
            var panes = new[] { new Pane("A", 1), new Pane("a", int.MaxValue) };
            Assert.AreEqual((1, int.MaxValue - 1), Calculate(int.MaxValue, 1, panes, Pallets).Plan);
        }

        [Test]
        public void NoFitIsDistinctFromInvalidData()
        {
            var result = Calculate(7, 0, new[] { new Pane("A", 8) }, Pallets);
            Assert.AreEqual(Status.NoFit, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void MissingOrIncompatibleDeclarationHasNoPlan()
        {
            var panes = new[] { new Pane("A", 8) };
            var unknown = Calculate(8, 1, panes, null);
            var incompatible = Calculate(8, 1, panes, CargoFit.Feature.None);
            Assert.AreEqual(Status.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(Status.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDimensionsAndIdsEvenAfterBlockedPane()
        {
            var pane = new Pane("A", 8);
            Assert.AreEqual(Status.InvalidInput, Calculate(0, 1, new[] { pane }, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(8, -1, new[] { pane }, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(8, 1, null, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(8, 1, new Pane[0], Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(7, 1, new[] { pane, pane }, Pallets).Status);
            Assert.AreEqual(Status.InvalidInput, Calculate(8, 1, new[] { new Pane(" ", 1) }, Pallets).Status);
            var invalid = Calculate(8, 1, new[] { new Pane("A", 0) }, Pallets);
            Assert.AreEqual(Status.InvalidInput, invalid.Status);
            Assert.IsNull(invalid.Plan);
        }
    }
}
