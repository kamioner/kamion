using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryGuardSlots;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament equipment, mm and g.
    public class B10207Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, int, int)[] Slots = { ("S", 180, 6), ("T", 60, 3) };

        private static (string Id, Kind Type, string SlotId, int LengthMm, int ThicknessMm, long MassG)[] Pieces()
            => new[] { ("z", Kind.ForearmGuard, "S", 180, 6, 90L), ("A", Kind.FingerTab, "T", 60, 3, 10L) };

        [Test]
        public void ExactLimitsFit()
        {
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, "P", 20, 120, Slots, Pieces());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(120L, result.Report.GrossG);
            Assert.IsTrue(result.Report.Fits);
            Assert.IsEmpty(result.Report.Violations);
        }

        [Test]
        public void TareAlonePushesGrossOverLimit()
        {
            var before = Check(Pallets, "P", 0, 119, Slots, Pieces()).Report;
            Assert.AreEqual(100L, before.GrossG);
            Assert.IsTrue(before.Fits);
            var after = Check(Pallets, "P", 20, 119, Slots, Pieces()).Report;
            Assert.AreEqual(120L, after.GrossG);
            Assert.IsFalse(after.Fits);
            Assert.AreEqual(1, after.Violations.Count);
            Assert.AreEqual((Issue.GrossMass, "P", (string)null, (string)null), after.Violations[0]);
        }

        [Test]
        public void AllIssuesRepeatInOrdinalOrderWithoutMutation()
        {
            var pieces = Pieces();
            pieces[0].SlotId = "T";
            var copy = pieces.Clone();
            var slots = new[] { ("T", 59, 2) };
            var first = Check(Pallets, "P", 20, 119, slots, pieces).Report;
            CollectionAssert.AreEqual(new[]
            {
                (Issue.SharedSlot, "P", "A", "T"), (Issue.Length, "P", "A", "T"),
                (Issue.Thickness, "P", "A", "T"), (Issue.SharedSlot, "P", "z", "T"),
                (Issue.Length, "P", "z", "T"), (Issue.Thickness, "P", "z", "T"),
                (Issue.GrossMass, "P", null, null)
            }, first.Violations);
            Assert.AreEqual(copy, pieces);
            Assert.AreEqual(("T", 59, 2), slots[0]);
            Array.Reverse(pieces);
            var second = Check(Pallets, "P", 20, 119, slots, pieces).Report;
            CollectionAssert.AreEqual(first.Violations, second.Violations);
            Assert.AreEqual(first.GrossG, second.GrossG);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Report);
            var denied = Check(CargoFit.Feature.None, null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Status);
            Assert.IsNull(denied.Report);
        }

        [Test]
        public void RejectsBadIdsAndReferences()
        {
            var pieces = Pieces();
            Assert.Throws<ArgumentException>(() => Check(Pallets, " ", 0, 120, Slots, pieces));
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 120, new[] { Slots[0], Slots[0] }, pieces));
            pieces[0].SlotId = "s";
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 120, Slots, pieces));
            pieces[0].SlotId = "S";
            pieces[1].Id = "z";
            Assert.Throws<ArgumentException>(() => Check(Pallets, "P", 0, 120, Slots, pieces));
        }

        [Test]
        public void RejectsInvalidRangesAndOverflow()
        {
            var pieces = Pieces();
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, "P", 0, 120, null, pieces));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", -1, 120, Slots, pieces));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 0, Slots, pieces));
            Assert.Throws<OverflowException>(() => Check(Pallets, "P", long.MaxValue - 90, long.MaxValue, Slots, pieces));
            pieces[0].ThicknessMm = 0;
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 120, Slots, pieces));
            pieces[0].ThicknessMm = 6;
            pieces[0].MassG = 0;
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 120, Slots, pieces));
            pieces[0].MassG = 90;
            pieces[0].Type = (Kind)99;
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, "P", 0, 120, Slots, pieces));
        }
    }
}
