using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialSeal;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic event IDs, seals and simulation minutes.
    public class B7510Tests
    {
        static readonly Entry Start = new Entry("A", 0, Kind.Apply, "x");
        static readonly Entry Open = new Entry("B", 1, Kind.Open, "x", true);
        static readonly Entry Replace = new Entry("C", 2, Kind.Reseal, "y");

        static void Verify(Entry[] history, string scan, Outcome status, Reason reason,
            int count, string active, string failed = null, long minute = 2)
        {
            var result = Check(F.Pallets | F.Refrigeration, history, minute, scan);
            Assert.AreEqual(V.Compatible, result.Fit);
            Assert.IsTrue(result.Operation.HasValue);
            var op = result.Operation.Value;
            Assert.AreEqual(status, op.Status);
            Assert.AreEqual(reason, op.Failure);
            Assert.AreEqual(count, op.AcceptedEvents);
            Assert.AreEqual(active, op.ActiveSeal);
            Assert.AreEqual(failed, op.FailedEventId);
        }

        [Test] public void CargoGatePrecedesValidation()
        {
            foreach (F? f in new F?[] { null, (F)8, F.None, F.LooseBulk })
            {
                var result = Check(f, null, -1, null);
                Assert.AreEqual(f == F.None || f == F.LooseBulk ? V.Incompatible : V.Unknown, result.Fit);
                Assert.IsFalse(result.Operation.HasValue);
            }
        }

        [Test] public void InitialScanAtZero() =>
            Verify(new[] { Start }, "x", Outcome.Accepted, Reason.None, 1, "x", minute: 0);

        [Test] public void ReplacementAtScanMinute() =>
            Verify(new[] { Start, Open, Replace }, "y", Outcome.Accepted, Reason.None, 3, "y");

        [Test] public void OldScanFails() =>
            Verify(new[] { Start, Open, Replace }, "x", Outcome.Infeasible, Reason.ScanMismatch, 3, "y");

        [Test] public void CaseSensitiveScan() =>
            Verify(new[] { Start }, "X", Outcome.Infeasible, Reason.ScanMismatch, 1, "x");

        [Test] public void FirstUnauthorizedOpeningWins() =>
            Verify(new[] { Start, new Entry("B", 1, Kind.Open, "x"), Replace }, "wrong",
                Outcome.Infeasible, Reason.Unauthorized, 1, "x", "B");

        [Test] public void CannotOpenRetiredSeal() =>
            Verify(new[] { Start, Open, Replace, new Entry("D", 2, Kind.Open, "x", true) }, "y",
                Outcome.Infeasible, Reason.WrongSeal, 3, "y", "D");

        [Test] public void CannotRecycleFirstSeal() =>
            Verify(new[] { Start, Open, Replace, new Entry("D", 2, Kind.Open, "y", true),
                new Entry("E", 2, Kind.Reseal, "x") }, "x", Outcome.Infeasible, Reason.ReusedSeal, 4, null, "E");

        [Test] public void MissingReseal() =>
            Verify(new[] { Start, Open }, "x", Outcome.Infeasible, Reason.Unsealed, 2, null);

        [Test] public void NeverSealed() =>
            Verify(new Entry[0], "x", Outcome.Infeasible, Reason.Unsealed, 0, null);

        [Test] public void CannotReplaceClosedSeal() =>
            Verify(new[] { Start, Replace }, "y", Outcome.Infeasible, Reason.InvalidSequence, 1, "x", "C");

        [Test] public void CannotStartWithReseal() =>
            Verify(new[] { Replace }, "y", Outcome.Infeasible, Reason.InvalidSequence, 0, null, "C");

        [Test] public void DuplicateId() =>
            Verify(new[] { Start, new Entry("A", 1, Kind.Open, "x", true) }, "x",
                Outcome.InvalidData, Reason.DuplicateEvent, 1, "x", "A");

        [Test] public void ReversedMinutesAreNotSorted() =>
            Verify(new[] { Start, Open, new Entry("C", 0, Kind.Reseal, "y") }, "y",
                Outcome.InvalidData, Reason.TimeReversal, 2, null, "C");

        [Test] public void InvalidScan()
        {
            Verify(new[] { Start }, " ", Outcome.InvalidData, Reason.InvalidScan, 0, null);
            Verify(new[] { Start }, "x", Outcome.InvalidData, Reason.InvalidScan, 0, null, minute: -1);
        }

        [Test] public void MissingHistory() =>
            Verify(null, "x", Outcome.InvalidData, Reason.InvalidHistory, 0, null);

        [Test] public void MalformedEntries()
        {
            foreach (var e in new[] { default(Entry), new Entry(" ", 0, Kind.Apply, "x"),
                new Entry("A", 0, Kind.Apply, " x"), new Entry("A", -1, Kind.Apply, "x"),
                new Entry("A", 3, Kind.Apply, "x"), new Entry("A", 0, (Kind)99, "x") })
                Verify(new[] { e }, "x", Outcome.InvalidData, Reason.InvalidEvent, 0, null, e.Id);
        }

        [Test] public void OrdinalTieAtLongMaxIsRepeatableAndLeavesInputIntact()
        {
            var history = new[] { new Entry("a", long.MaxValue, Kind.Reseal, "y"),
                new Entry("Z", long.MaxValue, Kind.Open, "x", true),
                new Entry("A", long.MaxValue, Kind.Apply, "x") };
            var before = (Entry[])history.Clone();
            for (int i = 0; i < 2; i++)
                Verify(history, "y", Outcome.Accepted, Reason.None, 3, "y", minute: long.MaxValue);
            for (int i = 0; i < history.Length; i++) Assert.AreEqual(before[i], history[i]);
        }
    }
}
