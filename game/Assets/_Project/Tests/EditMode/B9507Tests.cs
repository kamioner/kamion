using System;
using Game.Gameplay;
using NUnit.Framework;
using Request = Game.Gameplay.PotteryRunBatch.Request;
using Session = Game.Gameplay.PotteryRunBatch.Session;
using WaitReason = Game.Gameplay.PotteryRunBatch.WaitReason;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie pottery kiln parameters and schedules (WORKING_VALUE).
    public sealed class B9507Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalAssignmentMatchesEarliestCompatibleSessionAndTracksRemainingAndWaiting()
        {
            var programs = new[] { "biscuit", "glaze", "stoneware" };
            var sessions = new[]
            {
                new Session("S-glaze-late", "glaze", 180, 4),
                new Session("S-glaze-early", "glaze", 120, 5),
                new Session("S-biscuit", "biscuit", 100, 3)
            };
            var requests = new[]
            {
                new Request("R3", "glaze", 60, 3),
                new Request("R1", "glaze", 10, 4),
                new Request("R6", "biscuit", 100, 1),
                new Request("R2", "glaze", 40, 2),
                new Request("R5", "stoneware", 15, 1),
                new Request("R4", "glaze", 70, 1)
            };

            var result = PotteryRunBatch.Evaluate(Pallets, programs, sessions, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);

            var output = result.Output;
            Assert.AreEqual(3, output.Assignments.Count);
            Assert.AreEqual("R1", output.Assignments[0].RequestId);
            Assert.AreEqual("S-glaze-early", output.Assignments[0].SessionId);
            Assert.AreEqual("glaze", output.Assignments[0].ProgramId);
            Assert.AreEqual(10L, output.Assignments[0].ArrivalMinute);
            Assert.AreEqual(4L, output.Assignments[0].Slots);

            Assert.AreEqual("R2", output.Assignments[1].RequestId);
            Assert.AreEqual("S-glaze-late", output.Assignments[1].SessionId);
            Assert.AreEqual(2L, output.Assignments[1].Slots);

            Assert.AreEqual("R4", output.Assignments[2].RequestId);
            Assert.AreEqual("S-glaze-early", output.Assignments[2].SessionId);
            Assert.AreEqual(1L, output.Assignments[2].Slots);

            Assert.AreEqual(3, output.Remaining.Count);
            Assert.AreEqual("S-biscuit", output.Remaining[0].SessionId);
            Assert.AreEqual(0L, output.Remaining[0].AssignedSlots);
            Assert.AreEqual(3L, output.Remaining[0].RemainingSlots);

            Assert.AreEqual("S-glaze-early", output.Remaining[1].SessionId);
            Assert.AreEqual(5L, output.Remaining[1].AssignedSlots);
            Assert.AreEqual(0L, output.Remaining[1].RemainingSlots);

            Assert.AreEqual("S-glaze-late", output.Remaining[2].SessionId);
            Assert.AreEqual(2L, output.Remaining[2].AssignedSlots);
            Assert.AreEqual(2L, output.Remaining[2].RemainingSlots);

            Assert.AreEqual(3, output.Waiting.Count);
            Assert.AreEqual("R5", output.Waiting[0].RequestId);
            Assert.AreEqual(WaitReason.NoSessionForProgram, output.Waiting[0].Reason);

            Assert.AreEqual("R3", output.Waiting[1].RequestId);
            Assert.AreEqual(WaitReason.InsufficientCapacity, output.Waiting[1].Reason);

            Assert.AreEqual("R6", output.Waiting[2].RequestId);
            Assert.AreEqual(WaitReason.RegistrationClosed, output.Waiting[2].Reason);
        }

        [Test]
        public void ArrivalAtCloseMinuteExcludesSessionWhileOneMinuteEarlierFits()
        {
            var programs = new[] { "glaze" };
            var sessions = new[]
            {
                new Session("S0", "glaze", 0, 2),
                new Session("S1", "glaze", 120, 4)
            };
            var requests = new[]
            {
                new Request("at-119", "glaze", 119, 2),
                new Request("at-120", "glaze", 120, 1),
                new Request("at-121", "glaze", 121, 1),
                new Request("at-0", "glaze", 0, 2)
            };

            var output = PotteryRunBatch.Evaluate(Pallets, programs, sessions, requests).Output;
            Assert.AreEqual(2, output.Assignments.Count);
            Assert.AreEqual("at-0", output.Assignments[0].RequestId);
            Assert.AreEqual("S1", output.Assignments[0].SessionId);
            Assert.AreEqual("at-119", output.Assignments[1].RequestId);
            Assert.AreEqual("S1", output.Assignments[1].SessionId);

            Assert.AreEqual(2, output.Remaining.Count);
            Assert.AreEqual("S0", output.Remaining[0].SessionId);
            Assert.AreEqual(2L, output.Remaining[0].RemainingSlots);
            Assert.AreEqual("S1", output.Remaining[1].SessionId);
            Assert.AreEqual(0L, output.Remaining[1].RemainingSlots);

            Assert.AreEqual(2, output.Waiting.Count);
            Assert.AreEqual("at-120", output.Waiting[0].RequestId);
            Assert.AreEqual(WaitReason.RegistrationClosed, output.Waiting[0].Reason);
            Assert.AreEqual("at-121", output.Waiting[1].RequestId);
            Assert.AreEqual(WaitReason.RegistrationClosed, output.Waiting[1].Reason);
        }

        [Test]
        public void RejectedOversizedRequestDoesNotConsumeOrBlockSmallerRequest()
        {
            var programs = new[] { "glaze" };
            var sessions = new[] { new Session("S1", "glaze", 100, 5) };
            var requests = new[]
            {
                new Request("r1", "glaze", 10, 4),
                new Request("r2", "glaze", 20, 3),
                new Request("r3", "glaze", 30, 1)
            };

            var output = PotteryRunBatch.Evaluate(Pallets, programs, sessions, requests).Output;
            Assert.AreEqual(2, output.Assignments.Count);
            Assert.AreEqual("r1", output.Assignments[0].RequestId);
            Assert.AreEqual("r3", output.Assignments[1].RequestId);
            Assert.AreEqual(5L, output.Remaining[0].AssignedSlots);
            Assert.AreEqual(0L, output.Remaining[0].RemainingSlots);
            Assert.AreEqual(1, output.Waiting.Count);
            Assert.AreEqual("r2", output.Waiting[0].RequestId);
            Assert.AreEqual(WaitReason.InsufficientCapacity, output.Waiting[0].Reason);
        }

        [Test]
        public void SameMinuteAndCloseTiesFollowOrdinalId()
        {
            var programs = new[] { "glaze" };
            var sessions = new[]
            {
                new Session("s-a", "glaze", 90, 2),
                new Session("s-B", "glaze", 90, 2)
            };
            var requests = new[]
            {
                new Request("r-z", "glaze", 10, 2),
                new Request("r-A", "glaze", 10, 2),
                new Request("r-m", "glaze", 10, 1)
            };

            var output = PotteryRunBatch.Evaluate(Pallets, programs, sessions, requests).Output;
            Assert.AreEqual(2, output.Assignments.Count);
            Assert.AreEqual("r-A", output.Assignments[0].RequestId);
            Assert.AreEqual("s-B", output.Assignments[0].SessionId);
            Assert.AreEqual("r-m", output.Assignments[1].RequestId);
            Assert.AreEqual("s-a", output.Assignments[1].SessionId);

            Assert.AreEqual("s-B", output.Remaining[0].SessionId);
            Assert.AreEqual(0L, output.Remaining[0].RemainingSlots);
            Assert.AreEqual("s-a", output.Remaining[1].SessionId);
            Assert.AreEqual(1L, output.Remaining[1].RemainingSlots);

            Assert.AreEqual(1, output.Waiting.Count);
            Assert.AreEqual("r-z", output.Waiting[0].RequestId);
            Assert.AreEqual(WaitReason.InsufficientCapacity, output.Waiting[0].Reason);
        }

        [Test]
        public void ExtremeLongBoundariesDoNotOverflow()
        {
            var programs = new[] { "glaze" };
            var sessions = new[]
            {
                new Session("S-max-2", "glaze", long.MaxValue, long.MaxValue),
                new Session("S-max-1", "glaze", long.MaxValue, long.MaxValue)
            };
            var requests = new[]
            {
                new Request("r-max", "glaze", long.MaxValue - 1, long.MaxValue),
                new Request("r-closed", "glaze", long.MaxValue, 1)
            };

            var output = PotteryRunBatch.Evaluate(Pallets, programs, sessions, requests).Output;
            Assert.AreEqual(1, output.Assignments.Count);
            Assert.AreEqual("S-max-1", output.Assignments[0].SessionId);
            Assert.AreEqual(long.MaxValue, output.Remaining[0].AssignedSlots);
            Assert.AreEqual(0L, output.Remaining[0].RemainingSlots);
            Assert.AreEqual(0L, output.Remaining[1].AssignedSlots);
            Assert.AreEqual(long.MaxValue, output.Remaining[1].RemainingSlots);
            Assert.AreEqual(1, output.Waiting.Count);
            Assert.AreEqual("r-closed", output.Waiting[0].RequestId);
            Assert.AreEqual(WaitReason.RegistrationClosed, output.Waiting[0].Reason);
        }

        [Test]
        public void CargoFitGateReturnsAllThreeVerdictsBeforeValidation()
        {
            var unknown = PotteryRunBatch.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Output);

            var unknownBits = PotteryRunBatch.Evaluate((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);

            var incompatible = PotteryRunBatch.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            var missingPallets = PotteryRunBatch.Evaluate(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missingPallets.Status);
            Assert.IsNull(missingPallets.Output);

            var compatible = PotteryRunBatch.Evaluate(
                Pallets, Array.Empty<string>(), Array.Empty<Session>(), Array.Empty<Request>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Status);
            Assert.AreEqual(0, compatible.Output.Assignments.Count);
            Assert.AreEqual(0, compatible.Output.Remaining.Count);
            Assert.AreEqual(0, compatible.Output.Waiting.Count);

            var compatibleExtra = PotteryRunBatch.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<string>(), Array.Empty<Session>(), Array.Empty<Request>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Status);
            Assert.AreEqual(0, compatibleExtra.Output.Assignments.Count);
        }

        [Test]
        public void RejectsInvalidDataDistinctFromInfeasibility()
        {
            var programs = new[] { "glaze" };
            var emptyPrograms = Array.Empty<string>();
            var emptySessions = Array.Empty<Session>();
            var emptyRequests = Array.Empty<Request>();
            var validSession = new Session("S1", "glaze", 60, 4);
            var validRequest = new Request("R1", "glaze", 10, 2);

            Assert.Throws<ArgumentNullException>(() => PotteryRunBatch.Evaluate(Pallets, null, emptySessions, emptyRequests));
            Assert.Throws<ArgumentNullException>(() => PotteryRunBatch.Evaluate(Pallets, emptyPrograms, null, emptyRequests));
            Assert.Throws<ArgumentNullException>(() => PotteryRunBatch.Evaluate(Pallets, emptyPrograms, emptySessions, null));

            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, new[] { " " }, emptySessions, emptyRequests));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, new[] { "glaze", "glaze" }, emptySessions, emptyRequests));

            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession, validSession }, emptyRequests));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { new Session(" ", "glaze", 60, 4) }, emptyRequests));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { new Session("S1", "unknown", 60, 4) }, emptyRequests));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { new Session("S1", "glaze", -1, 4) }, emptyRequests));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { new Session("S1", "glaze", 60, 0) }, emptyRequests));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { new Session("S1", "glaze", 60, -2) }, emptyRequests));

            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession }, new[] { validRequest, validRequest }));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession }, new[] { new Request(" ", "glaze", 10, 2) }));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession }, new[] { new Request("R1", "unknown", 10, 2) }));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession }, new[] { new Request("R1", "glaze", -1, 2) }));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession }, new[] { new Request("R1", "glaze", 10, 0) }));
            Assert.Throws<ArgumentException>(() => PotteryRunBatch.Evaluate(Pallets, programs, new[] { validSession }, new[] { new Request("R1", "glaze", 10, -3) }));

            var caseDistinct = PotteryRunBatch.Evaluate(
                Pallets, new[] { "glaze", "Glaze" }, emptySessions,
                new[] { new Request("r1", "Glaze", 5, 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, caseDistinct.Status);
            Assert.AreEqual(WaitReason.NoSessionForProgram, caseDistinct.Output.Waiting[0].Reason);
        }

        [Test]
        public void RepeatedAndPermutedRunsAreDeterministicAndPreserveInputs()
        {
            var programs = new[] { "biscuit", "glaze" };
            var sessionsA = new[]
            {
                new Session("S2", "glaze", 180, 4),
                new Session("S1", "glaze", 120, 5),
                new Session("SB", "biscuit", 90, 2)
            };
            var sessionsB = new[]
            {
                new Session("SB", "biscuit", 90, 2),
                new Session("S1", "glaze", 120, 5),
                new Session("S2", "glaze", 180, 4)
            };
            var requestsA = new[]
            {
                new Request("R3", "glaze", 40, 2),
                new Request("R1", "glaze", 10, 4),
                new Request("R2", "biscuit", 20, 3)
            };
            var requestsB = new[]
            {
                new Request("R2", "biscuit", 20, 3),
                new Request("R1", "glaze", 10, 4),
                new Request("R3", "glaze", 40, 2)
            };

            var origPrograms = (string[])programs.Clone();
            var origSessions = (Session[])sessionsA.Clone();
            var origRequests = (Request[])requestsA.Clone();

            var first = PotteryRunBatch.Evaluate(Pallets, programs, sessionsA, requestsA).Output;
            var second = PotteryRunBatch.Evaluate(Pallets, programs, sessionsB, requestsB).Output;

            CollectionAssert.AreEqual(first.Assignments, second.Assignments);
            CollectionAssert.AreEqual(first.Remaining, second.Remaining);
            CollectionAssert.AreEqual(first.Waiting, second.Waiting);

            CollectionAssert.AreEqual(origPrograms, programs);
            CollectionAssert.AreEqual(origSessions, sessionsA);
            CollectionAssert.AreEqual(origRequests, requestsA);
        }
    }
}
