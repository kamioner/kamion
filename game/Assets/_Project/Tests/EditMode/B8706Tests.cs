using System;
using Game.Gameplay;
using NUnit.Framework;
using Seal = Game.Gameplay.DairyHaulSeal;
using SealEvent = Game.Gameplay.DairyHaulSeal.SealEvent;
using Kind = Game.Gameplay.DairyHaulSeal.EventKind;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE). Window 600-720 min of the simulation
    // day; seal numbers are fictional.
    public sealed class B8706Tests
    {
        private const CargoFit.Feature Declared =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void TypicalSequenceReturnsActiveSealNumber()
        {
            var events = new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "SEAL-7A91"),
                new SealEvent("e2", 645, Kind.Remove, "SEAL-7A91"),
                new SealEvent("e3", 660, Kind.Apply, "SEAL-7B02"),
                new SealEvent("e4", 700, Kind.Remove, "SEAL-7B02"),
                new SealEvent("e5", 715, Kind.Apply, "SEAL-7C13")
            };
            var (fit, op) = Seal.Check(Declared, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.IsTrue(op.HasValue);
            var result = op.Value;
            Assert.AreEqual(Seal.Outcome.Ok, result.Status);
            Assert.AreEqual("SEAL-7C13", result.ActiveNumber);
            Assert.AreEqual(-1, result.EventIndex);
            Assert.IsNull(result.EventId);
            Assert.IsNull(result.Number);
        }

        [Test]
        public void ReapplyingRemovedSealReportsReusedSeal()
        {
            var events = new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "SEAL-7A91"),
                new SealEvent("e2", 645, Kind.Remove, "SEAL-7A91"),
                new SealEvent("e3", 650, Kind.Apply, "SEAL-7A91")
            };
            var (fit, op) = Seal.Check(Declared, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            var result = op.Value;
            Assert.AreEqual(Seal.Outcome.ReusedSeal, result.Status);
            Assert.AreEqual(2, result.EventIndex);
            Assert.AreEqual("e3", result.EventId);
            Assert.AreEqual("SEAL-7A91", result.Number);
            Assert.IsNull(result.ActiveNumber);
        }

        [Test]
        public void ViolationsAreReportedAtTheFirstOffendingEvent()
        {
            var mismatch = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "S-1"),
                new SealEvent("e2", 610, Kind.Remove, "S-2")
            });
            Assert.AreEqual(Seal.Outcome.NumberMismatch, mismatch.Operation.Value.Status);
            Assert.AreEqual(1, mismatch.Operation.Value.EventIndex);
            Assert.AreEqual("S-2", mismatch.Operation.Value.Number);
            var noActive = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Remove, "S-1")
            });
            Assert.AreEqual(Seal.Outcome.NoActiveSeal, noActive.Operation.Value.Status);
            Assert.AreEqual(0, noActive.Operation.Value.EventIndex);
            var doubleApply = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "S-1"),
                new SealEvent("e2", 610, Kind.Apply, "S-2")
            });
            Assert.AreEqual(Seal.Outcome.SealAlreadyActive, doubleApply.Operation.Value.Status);
            Assert.AreEqual(1, doubleApply.Operation.Value.EventIndex);
            var reapplyActive = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "S-1"),
                new SealEvent("e2", 610, Kind.Apply, "S-1")
            });
            Assert.AreEqual(Seal.Outcome.ReusedSeal, reapplyActive.Operation.Value.Status);
            var twoViolations = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "S-1"),
                new SealEvent("e2", 610, Kind.Apply, "S-2"),
                new SealEvent("e3", 620, Kind.Remove, "S-9")
            });
            Assert.AreEqual(Seal.Outcome.SealAlreadyActive, twoViolations.Operation.Value.Status);
            Assert.AreEqual(1, twoViolations.Operation.Value.EventIndex);
        }

        [Test]
        public void SameTimeEventsBreakTiesByOrdinalEventId()
        {
            var events = new[]
            {
                new SealEvent("e1", 0, Kind.Apply, "S-1"),
                new SealEvent("b", 50, Kind.Remove, "S-1"),
                new SealEvent("a", 50, Kind.Remove, "S-1")
            };
            var result = Seal.Check(Declared, 0, 100, events).Operation.Value;
            Assert.AreEqual(Seal.Outcome.NoActiveSeal, result.Status);
            Assert.AreEqual("b", result.EventId);
            Assert.AreEqual(1, result.EventIndex);
        }

        [Test]
        public void ServiceMayEndExactlyAtTheWindowBoundary()
        {
            var atEnd = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 720, Kind.Apply, "S-1")
            });
            Assert.AreEqual(Seal.Outcome.Ok, atEnd.Operation.Value.Status);
            Assert.AreEqual("S-1", atEnd.Operation.Value.ActiveNumber);
            var atStart = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "S-1")
            });
            Assert.AreEqual(Seal.Outcome.Ok, atStart.Operation.Value.Status);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var one = new[] { new SealEvent("e1", 600, Kind.Apply, "S-1") };
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, null).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, -1, 720, one).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 720, 720, one).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 721, 720, one).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 599, Kind.Apply, "S-1")
            }).Operation.Value.Status);
            var outside = Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 721, Kind.Apply, "S-1")
            }).Operation.Value;
            Assert.AreEqual(Seal.Outcome.InvalidData, outside.Status);
            Assert.AreEqual(0, outside.EventIndex);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "S-1"),
                new SealEvent("e1", 610, Kind.Apply, "S-2")
            }).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent(" ", 600, Kind.Apply, "S-1")
            }).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent(null, 600, Kind.Apply, "S-1")
            }).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent(" e1", 600, Kind.Apply, "S-1")
            }).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, null)
            }).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, Kind.Apply, " S-1")
            }).Operation.Value.Status);
            Assert.AreEqual(Seal.Outcome.InvalidData, Seal.Check(Declared, 600, 720, new[]
            {
                new SealEvent("e1", 600, (Kind)999, "S-1")
            }).Operation.Value.Status);
        }

        [Test]
        public void CargoFitGateVerdictsReturnNoResult()
        {
            var events = new[] { new SealEvent("e1", 600, Kind.Apply, "S-1") };
            var unknownNull = Seal.Check(null, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Operation);
            var unknownBits = Seal.Check((CargoFit.Feature)8, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsNull(unknownBits.Operation);
            var incompatibleNone = Seal.Check(CargoFit.Feature.None, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.IsNull(incompatibleNone.Operation);
            var incompatiblePalletsOnly = Seal.Check(CargoFit.Feature.Pallets, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatiblePalletsOnly.Fit);
            Assert.IsNull(incompatiblePalletsOnly.Operation);
            var compatible = Seal.Check(Declared | CargoFit.Feature.LooseBulk, 600, 720, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.IsTrue(compatible.Operation.HasValue);
            Assert.AreEqual(Seal.Outcome.Ok, compatible.Operation.Value.Status);
        }

        [Test]
        public void RepeatDoesNotMutateInputsAndGivesSameResult()
        {
            var events = new[]
            {
                new SealEvent("e1", 600, Kind.Apply, "SEAL-7A91"),
                new SealEvent("e2", 645, Kind.Remove, "SEAL-7A91"),
                new SealEvent("e3", 660, Kind.Apply, "SEAL-7B02")
            };
            var snapshot = new[]
            {
                new SealEvent(events[0].Id, events[0].Time, events[0].Kind, events[0].Number),
                new SealEvent(events[1].Id, events[1].Time, events[1].Kind, events[1].Number),
                new SealEvent(events[2].Id, events[2].Time, events[2].Kind, events[2].Number)
            };
            var first = Seal.Check(Declared, 600, 720, events);
            var second = Seal.Check(Declared, 600, 720, events);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Operation.Value.Status, second.Operation.Value.Status);
            Assert.AreEqual(first.Operation.Value.ActiveNumber, second.Operation.Value.ActiveNumber);
            Assert.AreEqual(first.Operation.Value.EventIndex, second.Operation.Value.EventIndex);
            Assert.AreEqual(first.Operation.Value.EventId, second.Operation.Value.EventId);
            Assert.AreEqual(first.Operation.Value.Number, second.Operation.Value.Number);
            Assert.AreEqual("SEAL-7B02", first.Operation.Value.ActiveNumber);
            for (int i = 0; i < events.Length; i++)
            {
                Assert.AreEqual(snapshot[i].Id, events[i].Id);
                Assert.AreEqual(snapshot[i].Time, events[i].Time);
                Assert.AreEqual(snapshot[i].Kind, events[i].Kind);
                Assert.AreEqual(snapshot[i].Number, events[i].Number);
            }
        }
    }
}
