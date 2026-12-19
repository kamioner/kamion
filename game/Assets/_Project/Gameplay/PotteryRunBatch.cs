using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunBatch
    {
        public enum WaitReason
        {
            NoSessionForProgram,
            RegistrationClosed,
            InsufficientCapacity
        }

        public readonly struct Session
        {
            public readonly string Id;
            public readonly string ProgramId;
            public readonly long CloseMinute;
            public readonly long Capacity;

            public Session(string id, string programId, long closeMinute, long capacity)
            {
                Id = id;
                ProgramId = programId;
                CloseMinute = closeMinute;
                Capacity = capacity;
            }
        }

        public readonly struct Request
        {
            public readonly string Id;
            public readonly string ProgramId;
            public readonly long ArrivalMinute;
            public readonly long Slots;

            public Request(string id, string programId, long arrivalMinute, long slots)
            {
                Id = id;
                ProgramId = programId;
                ArrivalMinute = arrivalMinute;
                Slots = slots;
            }
        }

        public readonly struct Assignment
        {
            public readonly string RequestId;
            public readonly string SessionId;
            public readonly string ProgramId;
            public readonly long ArrivalMinute;
            public readonly long Slots;

            internal Assignment(string requestId, string sessionId, string programId, long arrivalMinute, long slots)
            {
                RequestId = requestId;
                SessionId = sessionId;
                ProgramId = programId;
                ArrivalMinute = arrivalMinute;
                Slots = slots;
            }
        }

        public readonly struct SessionBalance
        {
            public readonly string SessionId;
            public readonly string ProgramId;
            public readonly long CloseMinute;
            public readonly long Capacity;
            public readonly long AssignedSlots;
            public readonly long RemainingSlots;

            internal SessionBalance(
                string sessionId, string programId, long closeMinute,
                long capacity, long assignedSlots, long remainingSlots)
            {
                SessionId = sessionId;
                ProgramId = programId;
                CloseMinute = closeMinute;
                Capacity = capacity;
                AssignedSlots = assignedSlots;
                RemainingSlots = remainingSlots;
            }
        }

        public readonly struct WaitingEntry
        {
            public readonly string RequestId;
            public readonly string ProgramId;
            public readonly long ArrivalMinute;
            public readonly long Slots;
            public readonly WaitReason Reason;

            internal WaitingEntry(
                string requestId, string programId, long arrivalMinute, long slots, WaitReason reason)
            {
                RequestId = requestId;
                ProgramId = programId;
                ArrivalMinute = arrivalMinute;
                Slots = slots;
                Reason = reason;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Assignment> Assignments { get; }
            public IReadOnlyList<SessionBalance> Remaining { get; }
            public IReadOnlyList<WaitingEntry> Waiting { get; }

            internal Result(
                List<Assignment> assignments,
                List<SessionBalance> remaining,
                List<WaitingEntry> waiting)
            {
                Assignments = assignments.AsReadOnly();
                Remaining = remaining.AsReadOnly();
                Waiting = waiting.AsReadOnly();
            }
        }

        private sealed class SessionState
        {
            public readonly Session Definition;
            public long RemainingSlots;

            public SessionState(Session definition)
            {
                Definition = definition;
                RemainingSlots = definition.Capacity;
            }
        }

        // Assigns indivisible batch requests in arrival order (tie-break: ordinal ID) to the
        // earliest compatible kiln session (registration close minute, tie-break: ordinal ID)
        // with remaining slots and CloseMinute strictly after ArrivalMinute.
        // Registration window is half-open [0, CloseMinute): arriving at CloseMinute excludes the session.
        // Rejected requests do not consume slots and are returned in Waiting.
        public static (CargoFit.Verdict Status, Result Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<string> programIds,
            IReadOnlyList<Session> sessions,
            IReadOnlyList<Request> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (programIds == null) throw new ArgumentNullException(nameof(programIds));
            if (sessions == null) throw new ArgumentNullException(nameof(sessions));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var programs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var programId in programIds)
            {
                if (string.IsNullOrWhiteSpace(programId) || !programs.Add(programId))
                    throw new ArgumentException("Expected unique non-whitespace program IDs.", nameof(programIds));
            }

            var sessionIds = new HashSet<string>(StringComparer.Ordinal);
            var orderedSessions = new SessionState[sessions.Count];
            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (string.IsNullOrWhiteSpace(session.Id) || !sessionIds.Add(session.Id))
                    throw new ArgumentException("Expected unique non-whitespace session IDs.", nameof(sessions));
                if (string.IsNullOrWhiteSpace(session.ProgramId) || !programs.Contains(session.ProgramId))
                    throw new ArgumentException("Session references an undefined program ID.", nameof(sessions));
                if (session.CloseMinute < 0 || session.Capacity <= 0)
                    throw new ArgumentException("Session close minute must be >= 0 and capacity must be > 0.", nameof(sessions));
                orderedSessions[i] = new SessionState(session);
            }

            var requestIds = new HashSet<string>(StringComparer.Ordinal);
            var requestOrder = new int[requests.Count];
            for (int i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                if (string.IsNullOrWhiteSpace(request.Id) || !requestIds.Add(request.Id))
                    throw new ArgumentException("Expected unique non-whitespace request IDs.", nameof(requests));
                if (string.IsNullOrWhiteSpace(request.ProgramId) || !programs.Contains(request.ProgramId))
                    throw new ArgumentException("Request references an undefined program ID.", nameof(requests));
                if (request.ArrivalMinute < 0 || request.Slots <= 0)
                    throw new ArgumentException("Request arrival minute must be >= 0 and slots must be > 0.", nameof(requests));
                requestOrder[i] = i;
            }

            Array.Sort(orderedSessions, (a, b) =>
            {
                int closeCmp = a.Definition.CloseMinute.CompareTo(b.Definition.CloseMinute);
                return closeCmp != 0 ? closeCmp : string.CompareOrdinal(a.Definition.Id, b.Definition.Id);
            });

            Array.Sort(requestOrder, (a, b) =>
            {
                int timeCmp = requests[a].ArrivalMinute.CompareTo(requests[b].ArrivalMinute);
                return timeCmp != 0 ? timeCmp : string.CompareOrdinal(requests[a].Id, requests[b].Id);
            });

            var assignments = new List<Assignment>();
            var waiting = new List<WaitingEntry>();

            foreach (int index in requestOrder)
            {
                var request = requests[index];
                bool hasSessionForProgram = false;
                bool hasOpenSession = false;
                bool assigned = false;

                for (int s = 0; s < orderedSessions.Length; s++)
                {
                    var state = orderedSessions[s];
                    if (!string.Equals(state.Definition.ProgramId, request.ProgramId, StringComparison.Ordinal))
                        continue;

                    hasSessionForProgram = true;
                    if (request.ArrivalMinute >= state.Definition.CloseMinute)
                        continue;

                    hasOpenSession = true;
                    if (state.RemainingSlots < request.Slots)
                        continue;

                    // Checked guard above guarantees 0 <= RemainingSlots - Slots <= Capacity (no underflow/overflow).
                    state.RemainingSlots -= request.Slots;
                    assignments.Add(new Assignment(
                        request.Id, state.Definition.Id, request.ProgramId,
                        request.ArrivalMinute, request.Slots));
                    assigned = true;
                    break;
                }

                if (!assigned)
                {
                    WaitReason reason = !hasSessionForProgram
                        ? WaitReason.NoSessionForProgram
                        : !hasOpenSession
                            ? WaitReason.RegistrationClosed
                            : WaitReason.InsufficientCapacity;
                    waiting.Add(new WaitingEntry(
                        request.Id, request.ProgramId, request.ArrivalMinute, request.Slots, reason));
                }
            }

            var remaining = new List<SessionBalance>(orderedSessions.Length);
            for (int s = 0; s < orderedSessions.Length; s++)
            {
                var state = orderedSessions[s];
                long assignedSlots = state.Definition.Capacity - state.RemainingSlots;
                remaining.Add(new SessionBalance(
                    state.Definition.Id, state.Definition.ProgramId, state.Definition.CloseMinute,
                    state.Definition.Capacity, assignedSlots, state.RemainingSlots));
            }

            return (status, new Result(assignments, remaining, waiting));
        }
    }
}
