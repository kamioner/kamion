using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DartsBoardBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional amounts in grosze and simulation minutes.
    public class B11114Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long)[] One = { ("A", 500) };
        static readonly (string, long, long)[] None = { };

        [Test]
        public void IncludesDeadlineAndKeepsLateAndMissingBonds()
        {
            var boards = new[] { ("B", 700L), ("A", 500L), ("C", 300L), ("D", 200L) };
            var events = new[] { ("B", 1439L, 100L), ("A", 1440L, 0L), ("C", 1441L, 0L) };
            var first = Settle(Pallets, boards, events, 1440);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Status.Settled, first.State);
            var s = first.Result.Value;
            Assert.AreEqual(1700L, s.TotalGr);
            Assert.AreEqual(1100L, s.ReleasedGr);
            Assert.AreEqual(600L, s.RetainedGr);
            Assert.AreEqual(s.TotalGr, s.ReleasedGr + s.RetainedGr);
            Assert.AreEqual(first, Settle(Pallets, boards, events, 1440));
            Assert.AreEqual(("B", 700L), boards[0]);
            Assert.AreEqual(("B", 1439L, 100L), events[0]);
        }

        [Test]
        public void CapsDamagePerBoard()
        {
            var boards = new[] { ("A", 500L), ("a", 900L) };
            var events = new[] { ("a", 0L, 0L), ("A", 0L, long.MaxValue) };
            var s = Settle(Pallets, boards, events, 0).Result.Value;
            Assert.AreEqual(900L, s.ReleasedGr);
            Assert.AreEqual(500L, s.RetainedGr);
            Assert.AreEqual(s.TotalGr, s.ReleasedGr + s.RetainedGr);
        }

        [Test]
        public void RejectsDuplicateWithoutPartialResult()
        {
            var events = new[] { ("A", 1L, 20L), ("A", 2L, 0L) };
            var duplicate = Settle(Pallets, One, events, 2);
            Assert.AreEqual(Status.InvalidData, duplicate.State);
            Assert.IsNull(duplicate.Result);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, One, events, 1).State);
        }

        [Test]
        public void ValidatesManifestAndLog()
        {
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, null, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, One, null, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, One, None, -1).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { (" ", 1L) }, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { ("A", -1L) }, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { ("A", 1L), ("A", 2L) }, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, One, new[] { ("X", 0L, 0L) }, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, One, new[] { ("A", -1L, 0L) }, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, One, new[] { ("A", 0L, -1L) }, 0).State);
        }

        [Test]
        public void ChecksOverflowAtManifestLimit()
        {
            var boards = new[] { ("A", long.MaxValue), ("B", 1L) };
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, boards, None, 0).State);
            boards[1] = ("B", 0L);
            Assert.AreEqual(long.MaxValue, Settle(Pallets, boards, None, 0).Result.Value.RetainedGr);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Settle(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.BlockedByCargoFit, unknown.State);
            Assert.IsNull(unknown.Result);
            var blocked = Settle(CargoFit.Feature.None, One, None, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Status.BlockedByCargoFit, blocked.State);
            Assert.IsNull(blocked.Result);
        }
    }
}
