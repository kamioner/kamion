using System;
using Game.Gameplay;
using NUnit.Framework;
using P = Game.Gameplay.LaneDockOrder.Pallet;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic bowling alley delivery manifests.
    public sealed class B5707Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static readonly string[] Plan = { "Z", "B", "A", "C" };

        [Test]
        public void EqualStopsAndIndependentLanesAreAccessible()
        {
            var result = LaneDockOrder.Check(Load | CargoFit.Feature.Refrigeration, Plan,
                new[] { new P("p", "L", "C"), new P("P", "R", "Z"),
                    new P("q", "R", "Z"), new P("r", "R", "B") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsEmpty(result.Blockages);
        }

        [Test]
        public void FirstPerLaneIncludesOnlyLaterStopsInDoorOrder()
        {
            var plan = (string[])Plan.Clone();
            var pallets = new[] {
                new P("start", "a", "Z"), new P("equal", "a", "B"),
                new P("z", "a", "A"), new P("other", "Z", "C"),
                new P("b", "a", "A"), new P("c", "a", "C"),
                new P("target", "a", "B"), new P("ignored", "a", "Z"),
                new P("second", "Z", "A") };
            var original = (P[])pallets.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = LaneDockOrder.Check(Load, plan, pallets);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                var blocks = result.Blockages;
                Assert.AreEqual(2, blocks.Count);
                Assert.AreEqual("Z", blocks[0].LaneId);
                Assert.AreEqual("second", blocks[0].PalletId);
                CollectionAssert.AreEqual(new[] { "other" }, blocks[0].BlockerIds);
                Assert.AreEqual("a", blocks[1].LaneId);
                Assert.AreEqual("target", blocks[1].PalletId);
                CollectionAssert.AreEqual(new[] { "z", "b", "c" }, blocks[1].BlockerIds);
                CollectionAssert.AreEqual(original, pallets);
                CollectionAssert.AreEqual(Plan, plan);
            }
        }

        [Test]
        public void EmptyManifestIsClear()
        {
            Assert.IsEmpty(LaneDockOrder.Check(Load, Array.Empty<string>(), Array.Empty<P>()).Blockages);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(int.MaxValue, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase((int)CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void NoOperationWithoutFit(int? flags, CargoFit.Verdict expected)
        {
            var result = LaneDockOrder.Check((CargoFit.Feature?)flags, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Blockages);
        }

        [TestCase(null, "L", "A")]
        [TestCase(" ", "L", "A")]
        [TestCase("p", "", "A")]
        [TestCase("p", "L", null)]
        [TestCase("p", "L", "a")]
        public void InvalidPallet(string id, string lane, string stop)
        {
            Assert.Throws<ArgumentException>(() =>
                LaneDockOrder.Check(Load, Plan, new[] { new P(id, lane, stop) }));
        }

        [Test]
        public void RejectsDuplicateEvenAfterBlockage()
        {
            Assert.Throws<ArgumentException>(() => LaneDockOrder.Check(Load, Plan,
                new[] { new P("x", "L", "C"), new P("y", "L", "Z"), new P("x", "R", "A") }));
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = Array.Empty<P>();
            Assert.Throws<ArgumentNullException>(() => LaneDockOrder.Check(Load, null, empty));
            Assert.Throws<ArgumentNullException>(() => LaneDockOrder.Check(Load, Plan, null));
            Assert.Throws<ArgumentException>(() => LaneDockOrder.Check(Load, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => LaneDockOrder.Check(Load, new[] { "Z", "Z" }, empty));
        }
    }
}
