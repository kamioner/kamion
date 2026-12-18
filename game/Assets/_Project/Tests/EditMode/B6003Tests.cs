using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardClothCuts;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions in mm.
    public class B6003Tests
    {
        [Test]
        public void ExactWidthAndLengthPreserveOrderAndRepeat()
        {
            var tables = new[] { new Table("z", 1400, 2500), new Table("A", 1200, 2200) };
            for (int i = 0; i < 2; i++)
            {
                var r = Plan(Feature.Pallets | Feature.Refrigeration, 1500, 4900, 50, tables);
                Assert.AreEqual(Verdict.Compatible, r.Verdict);
                Assert.AreEqual(Outcome.Complete, r.Status);
                Assert.AreEqual(2, r.Strips.Count);
                Assert.AreEqual("z", r.Strips[0].TableId);
                Assert.AreEqual(0L, r.Strips[0].StartMm);
                Assert.AreEqual(2600L, r.Strips[0].EndMm);
                Assert.AreEqual("A", r.Strips[1].TableId);
                Assert.AreEqual(2600L, r.Strips[1].StartMm);
                Assert.AreEqual(4900L, r.Strips[1].EndMm);
                Assert.AreEqual(0L, r.RemainingMm);
                Assert.IsNull(r.FirstUncutId);
                Assert.AreEqual("z", tables[0].Id);
                Assert.AreEqual("A", tables[1].Id);
            }
        }

        [Test]
        public void OneMillimetreTooWideCannotRotateOrSkip()
        {
            var r = Plan(Feature.Pallets, 1499, 5000, 50, new[] {
                new Table("a", 1300, 1800), new Table("A", 1400, 1200), new Table("b", 900, 900) });
            Assert.AreEqual(Outcome.TooNarrow, r.Status);
            Assert.AreEqual("A", r.FirstUncutId);
            Assert.AreEqual(1, r.Strips.Count);
            Assert.AreEqual(1900L, r.Strips[0].EndMm);
            Assert.AreEqual(3100L, r.RemainingMm);
        }

        [Test]
        public void OneMillimetreShortLeavesWholeRemainder()
        {
            var r = Plan(Feature.Pallets, 1500, 4899, 50, new[] {
                new Table("z", 1400, 2500), new Table("A", 1200, 2200), new Table("b", 900, 900) });
            Assert.AreEqual(Outcome.TooShort, r.Status);
            Assert.AreEqual("A", r.FirstUncutId);
            Assert.AreEqual(1, r.Strips.Count);
            Assert.AreEqual(2299L, r.RemainingMm);
        }

        [Test]
        public void BlockedCoursesDoNotInspectOrders()
        {
            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)9, Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void CheckBlocked(Feature? declared, Verdict expected)
        {
            var r = Plan(declared, 1500, 5000, 50, null);
            Assert.AreEqual(expected, r.Verdict);
            Assert.AreEqual(Outcome.Blocked, r.Status);
            Assert.AreEqual(0, r.Strips.Count);
            Assert.AreEqual(5000L, r.RemainingMm);
            Assert.IsNull(r.FirstUncutId);
        }

        [Test]
        public void InvalidDataRejectEntirePlan()
        {
            var a = new Table("a", 100, 200);
            Invalid(0, 500, 0, a);
            Invalid(500, -1, 0, a);
            Invalid(500, 500, -1, a);
            Invalid(500, 500, 0, null);
            Invalid(500, 500, 0, a, a);
            Invalid(500, 500, 0, a, new Table(" ", 1, 1));
            Invalid(500, 500, 0, new Table(null, 1, 1));
            Invalid(500, 500, 0, new Table("x", 0, 1));
            Invalid(500, 500, 0, new Table("x", 1, -1));
        }

        private static void Invalid(long width, long length, long allowance, params Table[] tables)
        {
            var r = Plan(Feature.Pallets, width, length, allowance, tables);
            Assert.AreEqual(Outcome.InvalidInput, r.Status);
            Assert.AreEqual(0, r.Strips.Count);
            Assert.AreEqual(length, r.RemainingMm);
        }

        [Test]
        public void OversizedAllowanceOrPaddedDimensionIsInvalid()
        {
            Invalid(500, 500, long.MaxValue, new Table("a", 1, 1));
            Invalid(500, 500, 1, new Table("a", long.MaxValue, 1));
            Invalid(500, 500, 1, new Table("a", 1, long.MaxValue));
        }

        [Test]
        public void PositionCannotWrapPastRollEnd()
        {
            var r = Plan(Feature.Pallets, 1, long.MaxValue, 0, new[] {
                new Table("a", 1, long.MaxValue), new Table("b", 1, 1) });
            Assert.AreEqual(Outcome.TooShort, r.Status);
            Assert.AreEqual(1, r.Strips.Count);
            Assert.AreEqual(long.MaxValue, r.Strips[0].EndMm);
            Assert.AreEqual(0L, r.RemainingMm);
        }
    }
}
