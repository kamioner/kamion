using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlassArtCrate;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic panel and crate interiors in mm.
    public class B5503Tests
    {
        private static readonly Box Panel = new Box("P", 80, 40, 5);
        private static readonly Box Upright = new Box("Z", 90, 50, 15);
        private static readonly Box Sideways = new Box("A", 50, 90, 15);

        [Test]
        public void PalletsWithOtherFeaturesAllowExactFit()
        {
            var result = Choose(Feature.Pallets | Feature.Refrigeration, Panel, 5, true,
                new[] { Upright });
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("Z", result.CrateId);
            Assert.AreEqual(false, result.Rotated);
        }

        [Test]
        public void SmallerRotatedInteriorWinsOnlyWithPermission()
        {
            var crates = new[] { new Box("B", 90, 50, 16), Sideways };
            var result = Choose(Feature.Pallets, Panel, 5, true, crates);
            Assert.AreEqual("A", result.CrateId);
            Assert.AreEqual(true, result.Rotated);
            Assert.AreEqual("B", Choose(Feature.Pallets, Panel, 5, false, crates).CrateId);
            Assert.AreEqual(Outcome.NoFit,
                Choose(Feature.Pallets, Panel, 5, false, new[] { Sideways }).Status);
        }

        [Test]
        public void PaddingOnBothSidesOfEveryAxisAndNoTipping()
        {
            var crates = new[] { new Box("a", 89, 50, 15), new Box("b", 90, 49, 15),
                new Box("c", 90, 50, 14), new Box("d", 90, 15, 50) };
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, Panel, 5, true, crates).Status);
        }

        [Test]
        public void TiesPreferUprightThenOrdinalWithoutReordering()
        {
            var lower = new Box("a", 90, 50, 15);
            var crates = new[] { Sideways, lower, Upright };
            var first = Choose(Feature.Pallets, Panel, 5, true, crates);
            Assert.AreEqual("Z", first.CrateId);
            Assert.AreEqual(false, first.Rotated);
            Assert.AreEqual(first, Choose(Feature.Pallets, Panel, 5, true, crates));
            Assert.AreEqual(first, Choose(Feature.Pallets, Panel, 5, true,
                new[] { Upright, lower, Sideways }));
            Assert.AreEqual("A", crates[0].Id);
            Assert.AreEqual("a", crates[1].Id);
            Assert.AreEqual("Z", crates[2].Id);
        }

        [Test]
        public void EmptyInventoryIsValid()
        {
            var result = Choose(Feature.Pallets, Panel, 5, false, Array.Empty<Box>());
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.NoFit, result.Status);
            Assert.IsNull(result.CrateId);
            Assert.IsNull(result.Rotated);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)128, Feature.None })
            {
                var result = Choose(declaration, default, -1, false, null);
                Assert.AreEqual(declaration == Feature.None ? Verdict.Incompatible : Verdict.Unknown,
                    result.Verdict);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.CrateId);
                Assert.IsNull(result.Rotated);
            }
        }

        [Test]
        public void InvalidInputCannotLeaveAPartialSelection()
        {
            var crates = new[] { Upright };
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, Panel, 5, false, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, Panel, -1, false, crates).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, default, 5, false, crates).Status);
            foreach (var bad in new[] { new Box("Z", 1, 1, 1), new Box(" ", 1, 1, 1),
                new Box("x", 0, 1, 1), new Box("y", 1, -1, 1), new Box("z", 1, 1, 0) })
            {
                var result = Choose(Feature.Pallets, Panel, 5, false, new[] { Upright, bad });
                Assert.AreEqual(Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.CrateId);
                Assert.IsNull(result.Rotated);
            }
        }

        [Test]
        public void LargeVolumesAndPaddingStayExact()
        {
            const int m = int.MaxValue;
            var crates = new[] { new Box("A", m, m, m), new Box("B", m, m, m - 1) };
            var result = Choose(Feature.Pallets, Panel, 0, true, crates);
            Assert.AreEqual("B", result.CrateId);
            Assert.AreEqual(false, result.Rotated);
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, Panel, m, true, crates).Status);
        }
    }
}
