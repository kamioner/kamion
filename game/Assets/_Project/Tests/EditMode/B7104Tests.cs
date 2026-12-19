using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileSpacers;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture dimensions in mm.
    public class B7104Tests
    {
        [Test]
        public void ExactFitThenNewCratePreservesOrder()
        {
            var tiles = new[] { new Tile("Z", 20), new Tile("a", 30), new Tile("A", 10), new Tile("B", 15) };
            var result = Pack(Pallets | Refrigeration, tiles, 63, 5, 3);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(2, result.Crates.Count);
            var first = result.Crates[0];
            var second = result.Crates[1];
            Assert.AreEqual(new[] { "Z", "a" }, first.TileIds);
            Assert.AreEqual(63, first.UsedMm);
            Assert.AreEqual(2, first.MatCount);
            Assert.AreEqual(1, first.SpacerCount);
            Assert.AreEqual(new[] { "A", "B" }, second.TileIds);
            Assert.AreEqual(38, second.UsedMm);
            Assert.AreEqual(1, second.SpacerCount);
        }

        [Test]
        public void OneMillimetreOverStartsWithoutSpacer()
        {
            var crates = Pack(Pallets, new[] { new Tile("a", 20), new Tile("b", 30) }, 62, 5, 3).Crates;
            Assert.AreEqual(2, crates.Count);
            Assert.AreEqual(30, crates[0].UsedMm);
            Assert.AreEqual(40, crates[1].UsedMm);
            Assert.AreEqual(0, crates[1].SpacerCount);
        }

        [Test]
        public void SingleExactFitAndOversize()
        {
            var tiles = new[] { new Tile("Z", 20) };
            Assert.AreEqual(30, Pack(Pallets, tiles, 30, 5, 3).Crates[0].UsedMm);
            var result = Pack(Pallets, tiles, 29, 5, 3);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual("Z", result.OversizedTileId);
            Assert.IsNull(result.Crates);
        }

        [Test]
        public void NoPartialPlanOnLateFailure()
        {
            var tiles = new[] { new Tile("x", 20), new Tile("y", 20), new Tile("z", 21), new Tile("a", 22) };
            var result = Pack(Pallets, tiles, 30, 5, 3);
            Assert.AreEqual("z", result.OversizedTileId);
            Assert.IsNull(result.Crates);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Pack(null, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Crates);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Pack((CargoFit.Feature)128, null, 0, 0, 0).Verdict);
            var missing = Pack(None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.AreEqual(Outcome.Blocked, missing.Status);
            Assert.IsNull(missing.Crates);
        }

        [Test]
        public void InvalidManifestBeforeFeasibility()
        {
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, null, 20, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, Array.Empty<Tile>(), 20, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, new[] { new Tile(null, 1) }, 20, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, new[] { new Tile(" ", 1) }, 20, 1, 1).Status);
            var duplicate = Pack(Pallets, new[] { new Tile("a", 30), new Tile("a", 1) }, 20, 1, 1);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Crates);
        }

        [Test]
        public void RejectNonPositiveDimensions()
        {
            var tiles = new[] { new Tile("x", 1) };
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, tiles, 0, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, tiles, 20, -1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, tiles, 20, 1, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, new[] { new Tile("x", 0) }, 20, 1, 1).Status);
        }

        [Test]
        public void LargeDimensionsCannotWrap()
        {
            const int max = int.MaxValue;
            var tiles = new[] { new Tile("x", max - 2), new Tile("y", 1) };
            var crates = Pack(Pallets, tiles, max, 1, max).Crates;
            Assert.AreEqual(2, crates.Count);
            Assert.AreEqual(max, crates[0].UsedMm);
            Assert.AreEqual(3, crates[1].UsedMm);
            Assert.AreEqual(Outcome.Infeasible, Pack(Pallets, tiles, max, max, 1).Status);
        }

        [Test]
        public void RepeatableAndIndependentOfInput()
        {
            var tiles = new[] { new Tile("z", 2), new Tile("a", 4), new Tile("b", 3) };
            var original = (Tile[])tiles.Clone();
            var first = Pack(Pallets, tiles, 15, 2, 1).Crates;
            var again = Pack(Pallets, tiles, 15, 2, 1).Crates;
            Assert.AreEqual(original, tiles);
            Assert.AreEqual(1, again.Count);
            Assert.AreEqual(2, again[0].SpacerCount);
            Assert.AreEqual(15, again[0].UsedMm);
            Assert.AreEqual(first[0].TileIds, again[0].TileIds);
            tiles[0] = default;
            Assert.AreEqual("z", first[0].TileIds[0]);
        }
    }
}
