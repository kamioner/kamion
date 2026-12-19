using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialSeal
    {
        public enum Kind { Apply, Open, Reseal }
        public enum Outcome { Accepted, InvalidData, Infeasible }
        public enum Reason
        {
            None, InvalidScan, InvalidHistory, InvalidEvent, DuplicateEvent, TimeReversal,
            InvalidSequence, Unauthorized, WrongSeal, ReusedSeal, Unsealed, ScanMismatch
        }

        public readonly struct Entry
        {
            public readonly string Id, SealId;
            public readonly long Minute;
            public readonly Kind Action;
            public readonly bool Authorized;

            public Entry(string id, long minute, Kind action, string sealId, bool authorized = false)
            {
                Id = id;
                Minute = minute;
                Action = action;
                SealId = sealId;
                Authorized = authorized;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly Reason Failure;
            // Last confirmed state. For a failed scan, AcceptedEvents equals the history length.
            public readonly int AcceptedEvents;
            public readonly string ActiveSeal, FailedEventId;

            internal Result(Outcome status, Reason failure, int accepted, string active, string failedId)
            {
                Status = status;
                Failure = failure;
                AcceptedEvents = accepted;
                ActiveSeal = active;
                FailedEventId = failedId;
            }
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // One crate, absolute simulation minutes. Scan follows all events in its minute.
        public static (CargoFit.Verdict Fit, Result? Operation) Check(CargoFit.Feature? declared,
            IReadOnlyList<Entry> history, long scanMinute, string scannedSeal)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            int accepted = 0;
            string active = null;
            Result Invalid(Reason reason, string id = null) =>
                new Result(Outcome.InvalidData, reason, accepted, active, id);
            Result Reject(Reason reason, string id = null) =>
                new Result(Outcome.Infeasible, reason, accepted, active, id);

            if (history == null) return (fit, Invalid(Reason.InvalidHistory));
            if (scanMinute < 0 || !ValidId(scannedSeal)) return (fit, Invalid(Reason.InvalidScan));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            var batch = new List<Entry>();
            while (accepted < history.Count)
            {
                var minute = history[accepted].Minute;
                batch.Clear();
                for (int i = accepted; i < history.Count && history[i].Minute == minute; i++)
                    batch.Add(history[i]);
                batch.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

                foreach (var e in batch)
                {
                    if (minute < 0 || minute > scanMinute || !ValidId(e.Id) || !ValidId(e.SealId))
                        return (fit, Invalid(Reason.InvalidEvent, e.Id));
                    if (accepted > 0 && minute < history[accepted - 1].Minute)
                        return (fit, Invalid(Reason.TimeReversal, e.Id));
                    if (!ids.Add(e.Id)) return (fit, Invalid(Reason.DuplicateEvent, e.Id));

                    switch (e.Action)
                    {
                        case Kind.Apply:
                        case Kind.Reseal:
                            if (active != null || (e.Action == Kind.Apply) != (accepted == 0))
                                return (fit, Reject(Reason.InvalidSequence, e.Id));
                            if (!used.Add(e.SealId)) return (fit, Reject(Reason.ReusedSeal, e.Id));
                            active = e.SealId;
                            break;
                        case Kind.Open:
                            if (active == null) return (fit, Reject(Reason.InvalidSequence, e.Id));
                            if (!e.Authorized) return (fit, Reject(Reason.Unauthorized, e.Id));
                            if (active != e.SealId) return (fit, Reject(Reason.WrongSeal, e.Id));
                            active = null;
                            break;
                        default:
                            return (fit, Invalid(Reason.InvalidEvent, e.Id));
                    }
                    accepted++;
                }
            }

            if (active == null) return (fit, Reject(Reason.Unsealed));
            if (active != scannedSeal) return (fit, Reject(Reason.ScanMismatch));
            return (fit, new Result(Outcome.Accepted, Reason.None, accepted, active, null));
        }
    }
}
