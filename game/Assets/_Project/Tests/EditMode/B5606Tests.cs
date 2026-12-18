using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandBayAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet IDs and stops.
    public class B5606Tests
    {
        const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [Test]
        public void FirstBlockerAndNearestEarlierStopInInputOrder()
        {
            var row = new[] { new Pallet("p", 1), new Pallet("z", 5), new Pallet("x", 5),
                new Pallet("a", 7), new Pallet("b", 4), new Pallet("c", 2) };
            var lanes = new[] { new Lane("Z", row),
                new Lane("A", new Pallet("d", int.MaxValue), new Pallet("e", 1)) };
            var original = (Pallet[])row.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Check(Load | CargoFit.Feature.Refrigeration, lanes);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual(2, result.Blocks.Count);
                Assert.AreEqual("Z", result.Blocks[0].LaneId);
                Assert.AreEqual("z", result.Blocks[0].Blocker.Id);
                Assert.AreEqual("b", result.Blocks[0].Blocked.Id);
                Assert.AreEqual("A", result.Blocks[1].LaneId);
                Assert.AreEqual("d", result.Blocks[1].Blocker.Id);
                Assert.AreEqual("e", result.Blocks[1].Blocked.Id);
                CollectionAssert.AreEqual(original, row);
            }
        }

        [Test]
        public void EmptyEqualAndSeparateLanesStayClear()
        {
            Assert.IsEmpty(Check(Load, Array.Empty<Lane>()).Blocks);
            Assert.IsEmpty(Check(Load, new[] { new Lane("empty"),
                new Lane("T", new Pallet("P", 4), new Pallet("p", 4), new Pallet("q", 5)),
                new Lane("t", new Pallet("r", 1)) }).Blocks);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Blocks);
            var invalid = Check((CargoFit.Feature)128 | Load, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Blocks);
            var missing = Check(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Blocks);
        }

        [Test]
        public void RejectsMissingAndRepeatedDefinitions()
        {
            var p = new Pallet("p", 1);
            Assert.Throws<ArgumentNullException>(() => Check(Load, null));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Lane("a", null) }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Lane(" ", p) }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Lane("a"), new Lane("a") }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Lane("a", new Pallet(null, 1)) }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Lane("a", p, p) }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { new Lane("a", p), new Lane("b", p) }));
        }

        [TestCase(0)]
        [TestCase(int.MinValue)]
        public void RejectsInvalidStopEvenAfterBlock(int stop)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Load, new[] {
                new Lane("a", new Pallet("p", 2), new Pallet("q", 1), new Pallet("r", stop)) }));
        }
    }
}
