using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CragHallDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional hall contract, absolute simulation minutes.
    public class B9207Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Interval[] Empty = new Interval[0];

        [Test]
        public void MergesAndRepeatsWithoutReordering()
        {
            var windows = new[] { new Interval("b", 60, 80), new Interval("a", 10, 60) };
            var blocks = new[] { new Interval("y", 30, 50), new Interval("x", 20, 40) };
            var before = Find(Pallets, 15, 30, windows, Empty);
            Assert.AreEqual(15L, before.Unloading.Value.Start);
            Assert.AreEqual(45L, before.Unloading.Value.End);
            Assert.AreEqual(0L, before.Unloading.Value.Wait);
            var result = Find(Pallets, 15, 30, windows, blocks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(50L, result.Unloading.Value.Start);
            Assert.AreEqual(80L, result.Unloading.Value.End);
            Assert.AreEqual(35L, result.Unloading.Value.Wait);
            Assert.AreEqual(result, Find(Pallets, 15, 30, windows, blocks));
            Assert.AreEqual("b", windows[0].Id);
            Assert.AreEqual("y", blocks[0].Id);
        }

        [Test]
        public void EndsAtCompetitionStart()
        {
            var result = Find(Pallets, 8, 10, new[] { new Interval("a", 10, 40) },
                new[] { new Interval("x", 20, 40) });
            Assert.AreEqual(20L, result.Unloading.Value.End);
            Assert.AreEqual(2L, result.Unloading.Value.Wait);
        }

        [Test]
        public void CannotJoinFragmentsAcrossCompetition()
        {
            var result = Find(Pallets, 0, 6,
                new[] { new Interval("a", 0, 10), new Interval("b", 20, 30) },
                new[] { new Interval("x", 5, 25) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsFalse(result.Unloading.HasValue);
        }

        [Test]
        public void ChecksCargoFirst()
        {
            var unknown = Find(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsFalse(unknown.Unloading.HasValue);
            var rejected = Find(CargoFit.Feature.None, 0, 1, new[] { new Interval("a", 0, 1) }, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.IsFalse(rejected.Unloading.HasValue);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndOverflow()
        {
            var valid = new[] { new Interval("a", 1, 2) };
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, valid, valid).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, null, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 0, valid, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, long.MaxValue, 1, valid, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, valid,
                new[] { new Interval(" ", 2, 3) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, valid,
                new[] { new Interval("x", 2, 2) }).Status);
        }
    }
}
