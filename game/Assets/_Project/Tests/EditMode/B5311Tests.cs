using System;
using Game.Gameplay;
using NUnit.Framework;
using D = Game.Gameplay.LoomRolls.Defect;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic roll measurements in mm.
    public class B5311Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void NestedOverlappingAndTouchingDefectsLeaveEarliestTie()
        {
            var input = new[] { new D("z", 10, 12), new D("a", 3, 7),
                new D("A", 4, 5), new D("b", 6, 9), new D("c", 9, 10) };
            var original = (D[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var (status, r) = LoomRolls.Inspect(P | CargoFit.Feature.LooseBulk, 15, 3, input);
                Assert.AreEqual(CargoFit.Verdict.Compatible, status);
                Assert.AreEqual(6L, r.UsableMm);
                Assert.AreEqual(0L, r.FromMm);
                Assert.AreEqual(3L, r.ToMm);
                Assert.IsTrue(r.Accepted);
                for (int j = 0; j < input.Length; j++) Assert.AreEqual(original[j], input[j]);
            }
        }

        [Test]
        public void SeparatePiecesCannotFillOrder()
        {
            var r = LoomRolls.Inspect(P, 15, 7, new[] { new D("a", 2, 4), new D("b", 10, 12) }).Result;
            Assert.AreEqual(11L, r.UsableMm);
            Assert.AreEqual(4L, r.FromMm);
            Assert.AreEqual(10L, r.ToMm);
            Assert.AreEqual(6L, r.LongestMm);
            Assert.IsFalse(r.Accepted);
        }

        [Test]
        public void FullyDefectiveDoesNotOverflow()
        {
            var r = LoomRolls.Inspect(P, long.MaxValue, 1, new[] {
                new D("x", 0, long.MaxValue), new D("y", 0, long.MaxValue) }).Result;
            Assert.AreEqual(0L, r.UsableMm);
            Assert.AreEqual(0L, r.FromMm);
            Assert.AreEqual(0L, r.ToMm);
            Assert.IsFalse(r.Accepted);
        }

        [Test]
        public void CleanRollShorterThanOrder()
        {
            var r = LoomRolls.Inspect(P, 10, 11, Array.Empty<D>()).Result;
            Assert.AreEqual(10L, r.UsableMm);
            Assert.AreEqual(10L, r.LongestMm);
            Assert.IsFalse(r.Accepted);
        }

        [Test]
        public void LongestTailFitsExactly()
        {
            var r = LoomRolls.Inspect(P, long.MaxValue, long.MaxValue - 2, new[] { new D("a", 1, 2) }).Result;
            Assert.AreEqual(long.MaxValue - 1, r.UsableMm);
            Assert.AreEqual(2L, r.FromMm);
            Assert.AreEqual(long.MaxValue, r.ToMm);
            Assert.IsTrue(r.Accepted);
        }

        [Test]
        public void InvalidIntervals()
        {
            foreach (var d in new[] { new D("a", -1, 1), new D("a", 9, 11),
                new D("a", 10, 12), new D("a", 3, 3), new D("a", 4, 2) })
                Assert.Throws<ArgumentOutOfRangeException>(() => LoomRolls.Inspect(P, 10, 1, new[] { d }));
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => LoomRolls.Inspect(P, 10, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoomRolls.Inspect(P, 0, 1, Array.Empty<D>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoomRolls.Inspect(P, 10, 0, Array.Empty<D>()));
            Assert.Throws<ArgumentException>(() => LoomRolls.Inspect(P, 10, 1, new[] { new D(" ", 0, 1) }));
            Assert.Throws<ArgumentException>(() => LoomRolls.Inspect(P, 10, 1,
                new[] { new D("a", 0, 1), new D("a", 2, 3) }));
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = LoomRolls.Inspect(null, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = LoomRolls.Inspect(CargoFit.Feature.None, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }
    }
}
