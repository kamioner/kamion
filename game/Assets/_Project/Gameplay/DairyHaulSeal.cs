using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Door seal ledger for a refrigerated pallet haul (B-8706). Reconstructs the
    // seal state from the apply/remove events inside the service window and reports
    // the first violation, or the active seal number when the log is clean.
    public static class DairyHaulSeal
    {
        public enum EventKind { Apply, Remove }

        public enum Outcome
        {
            Ok,
            InvalidData,
            ReusedSeal,
            SealAlreadyActive,
            NumberMismatch,
            NoActiveSeal
        }

        // One log row. Time is in continuous simulation minutes.
        public readonly struct SealEvent
        {
            public readonly string Id;
            public readonly long Time;
            public readonly EventKind Kind;
            public readonly string Number;

            public SealEvent(string id, long time, EventKind kind, string number)
            {
                Id = id;
                Time = time;
                Kind = kind;
                Number = number;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            // Active seal number when Status is Ok (null when the door ended unsealed).
            public readonly string ActiveNumber;
            // Zero-based index in the input list of the first invalid event or violation; -1 when Ok.
            public readonly int EventIndex;
            public readonly string EventId;
            public readonly string Number;

            internal Result(Outcome status, string activeNumber = null, int eventIndex = -1,
                string eventId = null, string number = null)
            {
                Status = status;
                ActiveNumber = activeNumber;
                EventIndex = eventIndex;
                EventId = eventId;
                Number = number;
            }
        }

        private static bool ValidText(string value) =>
            !string.IsNullOrWhiteSpace(value) && value.Trim() == value;

        // The whole input is validated before any violation is reported (bad data
        // dominates). Events are then processed by time, ties by ordinal event id.
        // Instants live in [windowStart, windowEnd]: service may end exactly at the
        // window boundary. Only comparisons are used, so no long arithmetic can
        // overflow. The input list is never modified.
        public static (CargoFit.Verdict Fit, Result? Operation) Check(
            CargoFit.Feature? declared, long windowStart, long windowEnd,
            IReadOnlyList<SealEvent> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (events == null || windowStart < 0 || windowStart >= windowEnd)
                return (fit.Status, new Result(Outcome.InvalidData));

            var order = new List<KeyValuePair<SealEvent, int>>(events.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < events.Count; i++)
            {
                SealEvent e = events[i];
                if (!ValidText(e.Id) || !ids.Add(e.Id) || !ValidText(e.Number) ||
                    e.Kind < EventKind.Apply || e.Kind > EventKind.Remove ||
                    e.Time < windowStart || e.Time > windowEnd)
                    return (fit.Status, new Result(Outcome.InvalidData,
                        eventIndex: i, eventId: e.Id, number: e.Number));
                order.Add(new KeyValuePair<SealEvent, int>(e, i));
            }

            order.Sort((a, b) =>
            {
                int byTime = a.Key.Time.CompareTo(b.Key.Time);
                return byTime != 0 ? byTime : string.CompareOrdinal(a.Key.Id, b.Key.Id);
            });

            var used = new HashSet<string>(StringComparer.Ordinal);
            string active = null;
            foreach (var pair in order)
            {
                SealEvent e = pair.Key;
                int index = pair.Value;
                if (e.Kind == EventKind.Apply)
                {
                    // A number is burned once applied, active or removed: re-applying
                    // a removed seal is a violation.
                    if (used.Contains(e.Number))
                        return (fit.Status, new Result(Outcome.ReusedSeal,
                            eventIndex: index, eventId: e.Id, number: e.Number));
                    if (active != null)
                        return (fit.Status, new Result(Outcome.SealAlreadyActive,
                            eventIndex: index, eventId: e.Id, number: e.Number));
                    used.Add(e.Number);
                    active = e.Number;
                }
                else
                {
                    if (active == null)
                        return (fit.Status, new Result(Outcome.NoActiveSeal,
                            eventIndex: index, eventId: e.Id, number: e.Number));
                    if (!string.Equals(active, e.Number, StringComparison.Ordinal))
                        return (fit.Status, new Result(Outcome.NumberMismatch,
                            eventIndex: index, eventId: e.Id, number: e.Number));
                    active = null;
                }
            }

            return (fit.Status, new Result(Outcome.Ok, activeNumber: active));
        }
    }
}
