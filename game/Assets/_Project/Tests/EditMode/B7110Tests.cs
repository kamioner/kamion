using System;
using NUnit.Framework;
using Game.Gameplay;
using Tile = Game.Gameplay.KilnTileStacks.Tile;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stops and tile IDs.
    public class B7110Tests
    {
        private static string[] Plan() => new[] { "Z", "M", "A" };

        [Test]
        public void SameStopNeighboursAndIndependentStacks()
        {
            var result = KilnTileStacks.Check(Feature.Pallets | Feature.Refrigeration, Plan(),
                new[] { new[] { new Tile("a", "Z"), new Tile("A", "Z"), new Tile("b", "A") },
                    Array.Empty<Tile>(), new[] { new Tile("c", "M") } });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(true, result.Feasible);
            Assert.IsNull(result.Blockage);
        }

        [Test]
        public void EarlierStopWinsAcrossStacksAndLayers()
        {
            var plan = Plan();
            var stacks = new[]
            {
                new[] { new Tile("a", "A"), new Tile("b", "M") },
                new[] { new Tile("free", "Z"), new Tile("top", "M"), new Tile("middle", "A"),
                    new Tile("z", "Z"), new Tile("B", "Z") }
            };
            for (int i = 0; i < 2; i++)
            {
                var result = KilnTileStacks.Check(Feature.Pallets, plan, stacks);
                Assert.AreEqual(false, result.Feasible);
                var pair = result.Blockage.Value;
                Assert.AreEqual(2, pair.StackNumber);
                Assert.AreEqual("top", pair.BlockerId);
                Assert.AreEqual("B", pair.BlockedId);
                Assert.AreEqual("Z,M,A", string.Join(",", plan));
                Assert.AreEqual("free,top,middle,z,B", string.Join(",", Array.ConvertAll(stacks[1], t => t.Id)));
            }
        }

        [Test]
        public void OrdinalBlockerTie()
        {
            var result = KilnTileStacks.Check(Feature.Pallets, Plan(), new[]
            {
                new[] { new Tile("a", "M"), new Tile("1", "Z") },
                new[] { new Tile("Z", "A"), new Tile("2", "Z") }
            });
            Assert.AreEqual("Z", result.Blockage.Value.BlockerId);
            Assert.AreEqual(2, result.Blockage.Value.StackNumber);
            Assert.AreEqual("2", result.Blockage.Value.BlockedId);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Gate(null, Verdict.Unknown);
            Gate((Feature)(-1), Verdict.Unknown);
            Gate(Feature.None, Verdict.Incompatible);
            Gate(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void Gate(Feature? declared, Verdict expected)
        {
            var result = KilnTileStacks.Check(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Feasible);
            Assert.IsNull(result.Blockage);
        }

        [Test]
        public void InvalidManifestEvenAfterConflict()
        {
            const Feature p = Feature.Pallets;
            var tiles = new[] { new Tile("x", "A"), new Tile("y", "M") };
            var empty = Array.Empty<Tile[]>();
            Assert.Throws<ArgumentNullException>(() => KilnTileStacks.Check(p, null, empty));
            Assert.Throws<ArgumentNullException>(() => KilnTileStacks.Check(p, Plan(), null));
            Assert.Throws<ArgumentException>(() => KilnTileStacks.Check(p, new[] { "A", "A" }, empty));
            Assert.Throws<ArgumentException>(() => KilnTileStacks.Check(p, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => KilnTileStacks.Check(p, Plan(), new[] { tiles, null }));
            foreach (var bad in new[] { default(Tile), new Tile(" ", "Z"), new Tile("x", "Z"),
                new Tile("n", null), new Tile("n", "z") })
                Assert.Throws<ArgumentException>(() => KilnTileStacks.Check(p, Plan(),
                    new[] { tiles, new[] { bad } }));
        }

        [Test]
        public void EmptyManifest()
        {
            var result = KilnTileStacks.Check(Feature.Pallets, Array.Empty<string>(), Array.Empty<Tile[]>());
            Assert.AreEqual(true, result.Feasible);
            Assert.IsNull(result.Blockage);
        }
    }
}
