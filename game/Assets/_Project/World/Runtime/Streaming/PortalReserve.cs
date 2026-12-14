using System;
using System.Collections.Generic;

namespace Game.World.Streaming
{
    /// <summary>One in-memory trace per run. Supply event times in milliseconds
    /// from the same monotonic clock, never callback delivery times.</summary>
    public sealed class PortalReserve
    {
        public enum Direction { Forward, Reverse }
        public enum Event { Request, CollisionReady, FrontAxleArrival }
        public enum State { Incomplete, MissingReady, Late, JustInTime, Early }

        public struct Visit
        {
            public long? RequestMs { get; internal set; }
            public long? ReadyMs { get; internal set; }
            public long? ArrivalMs { get; internal set; }

            public long? ReserveMs => RequestMs.HasValue ? ArrivalMs - ReadyMs : null;

            public State Status
            {
                get
                {
                    if (!RequestMs.HasValue || !ArrivalMs.HasValue) return State.Incomplete;
                    if (!ReadyMs.HasValue) return State.MissingReady;
                    if (ReserveMs < 0) return State.Late;
                    return ReserveMs == 0 ? State.JustInTime : State.Early;
                }
            }
        }

        readonly Dictionary<(string, Direction, int), Visit> visits = new Dictionary<(string, Direction, int), Visit>();

        public Visit Get(string portalId, Direction direction, int visitIndex)
        {
            visits.TryGetValue((portalId, direction, visitIndex), out var visit);
            return visit;
        }

        // Replayed events retain the earliest occurrence, independent of delivery order.
        public void Record(string portalId, Direction direction, int visitIndex, Event kind, long timeMs)
        {
            if (string.IsNullOrWhiteSpace(portalId)) throw new ArgumentException(nameof(portalId));
            if (visitIndex < 0) throw new ArgumentOutOfRangeException(nameof(visitIndex));
            if (timeMs < 0) throw new ArgumentOutOfRangeException(nameof(timeMs));

            var key = (portalId, direction, visitIndex);
            visits.TryGetValue(key, out var visit);
            switch (kind)
            {
                case Event.Request:
                    visit.RequestMs = Math.Min(visit.RequestMs ?? timeMs, timeMs);
                    break;
                case Event.CollisionReady:
                    visit.ReadyMs = Math.Min(visit.ReadyMs ?? timeMs, timeMs);
                    break;
                case Event.FrontAxleArrival:
                    visit.ArrivalMs = Math.Min(visit.ArrivalMs ?? timeMs, timeMs);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
            visits[key] = visit;
        }
    }
}
