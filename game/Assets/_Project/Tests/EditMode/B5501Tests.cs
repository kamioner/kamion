using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Pane = Game.Gameplay.GlassArtGrid.Pane;

namespace Game.Tests.EditMode
{
    // Scenario examples are WORKING_VALUE.
    public class B5501Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)128, CargoFit.Feature.None })
            {
                var check = GlassArtGrid.Check(declared, 0, 0, null);
                Assert.AreEqual(declared == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, check.Status);
                Assert.IsFalse(check.InvalidData);
                Assert.IsNull(check.Grid);
            }
        }

        [Test]
        public void CompleteWithOrdinalIds()
        {
            var check = GlassArtGrid.Check(Pallets | CargoFit.Feature.Refrigeration, 1, 2,
                new[] { new Pane("a", 0, 1), new Pane("A", 0, 0) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.IsFalse(check.InvalidData);
            Assert.IsTrue(check.Grid.Complete);
            Assert.AreEqual(0L, check.Grid.MissingCount);
            Assert.IsFalse(check.Grid.Missing.Any());
        }

        [Test]
        public void GapsUseStableRowOrderAndSnapshot()
        {
            var panes = new[] { new Pane("B", 1, 0), new Pane("A", 0, 1) };
            var original = panes.ToArray();
            var check = GlassArtGrid.Check(Pallets, 2, 3, panes);
            var repeat = GlassArtGrid.Check(Pallets, 2, 3, panes);
            CollectionAssert.AreEqual(original, panes);
            panes[0] = default;
            Assert.IsFalse(check.InvalidData);
            Assert.IsFalse(check.Grid.Complete);
            Assert.AreEqual(4L, check.Grid.MissingCount);
            CollectionAssert.AreEqual(new[] { (0, 0), (0, 2), (1, 1), (1, 2) }, check.Grid.Missing);
            CollectionAssert.AreEqual(check.Grid.Missing, repeat.Grid.Missing);
        }

        [Test]
        public void EmptyDeliveryCountsWithoutIntOverflow()
        {
            var check = GlassArtGrid.Check(Pallets, int.MaxValue, int.MaxValue, new Pane[0]);
            Assert.AreEqual((long)int.MaxValue * int.MaxValue, check.Grid.MissingCount);
            Assert.AreEqual((0, 0), check.Grid.Missing.First());
        }

        static void Invalid(int rows, int columns, params Pane[] panes)
        {
            var check = GlassArtGrid.Check(Pallets, rows, columns, panes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.IsTrue(check.InvalidData);
            Assert.IsNull(check.Grid);
        }

        [Test]
        public void CollisionEvenWhenCountMatches()
        {
            Invalid(1, 2, new Pane("A", 0, 0), new Pane("B", 0, 0));
        }

        [Test]
        public void RejectsDuplicateAndBlankIds()
        {
            Invalid(1, 2, new Pane("A", 0, 0), new Pane("A", 0, 1));
            foreach (var id in new[] { null, "", " " })
                Invalid(1, 1, new Pane(id, 0, 0));
        }

        [Test]
        public void RejectsOutsideEachEdge()
        {
            Invalid(2, 3, new Pane("A", -1, 0));
            Invalid(2, 3, new Pane("A", 2, 0));
            Invalid(2, 3, new Pane("A", 0, -1));
            Invalid(2, 3, new Pane("A", 0, 3));
        }

        [Test]
        public void RejectsInvalidDimensionsAndNullList()
        {
            Invalid(0, 1);
            Invalid(1, -1);
            Invalid(1, 1, null);
        }
    }
}
