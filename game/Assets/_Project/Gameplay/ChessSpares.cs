using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessSpares
    {
        public enum Kind { Request, Return }

        // A return identifies the loan by the original request ID.
        public readonly struct Event
        {
            public readonly Kind Action;
            public readonly string RequestId;
            public readonly long Minute;

            public Event(Kind action, string requestId, long minute)
            {
                Action = action;
                RequestId = requestId;
                Minute = minute;
            }
        }

        public readonly struct Wait
        {
            public readonly string RequestId;
            public readonly long RequestedAt;
            public readonly long Minutes;

            internal Wait(Event request, long until)
            {
                RequestId = request.RequestId;
                RequestedAt = request.Minute;
                Minutes = checked(until - RequestedAt);
            }
        }

        public sealed class Report
        {
            public readonly int Available;
            public readonly IReadOnlyList<Wait> Issued;
            public readonly IReadOnlyList<Wait> Open;
            public readonly IReadOnlyList<string> OnLoan;

            internal Report(int available, List<Wait> issued, List<Wait> open, HashSet<string> loans)
            {
                Available = available;
                Issued = issued.AsReadOnly();
                Open = open.AsReadOnly();
                var ids = new List<string>(loans);
                ids.Sort(StringComparer.Ordinal);
                OnLoan = ids.AsReadOnly();
            }
        }

        // Process events in input order. Only pending requests compete for a returned clock.
        public static (CargoFit.Verdict Status, Report Result) Simulate(
            CargoFit.Feature? declared, int stock, long from, long until, IReadOnlyList<Event> events)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));
            if (from < 0) throw new ArgumentOutOfRangeException(nameof(from));
            if (until < from) throw new ArgumentOutOfRangeException(nameof(until));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var loans = new HashSet<string>(StringComparer.Ordinal);
            var issued = new List<Wait>();
            var pending = new SortedSet<Event>(Comparer<Event>.Create((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                return time != 0 ? time : string.CompareOrdinal(a.RequestId, b.RequestId);
            }));

            long previous = from;
            foreach (var item in events)
            {
                if (item.Minute < previous || item.Minute > until)
                    throw new ArgumentOutOfRangeException(nameof(events));
                previous = item.Minute;
                if (string.IsNullOrWhiteSpace(item.RequestId))
                    throw new ArgumentException("Missing request ID.", nameof(events));

                switch (item.Action)
                {
                    case Kind.Request:
                        if (item.Minute == until) throw new ArgumentOutOfRangeException(nameof(events));
                        if (!seen.Add(item.RequestId))
                            throw new ArgumentException("Duplicate request ID.", nameof(events));
                        pending.Add(item);
                        break;
                    case Kind.Return:
                        if (!loans.Remove(item.RequestId))
                            throw new ArgumentException("No active loan for this request.", nameof(events));
                        stock = checked(stock + 1);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(events));
                }

                // Each event introduces at most one new match.
                if (stock > 0 && pending.Count > 0)
                {
                    Event next = pending.Min;
                    pending.Remove(next);
                    loans.Add(next.RequestId);
                    issued.Add(new Wait(next, item.Minute));
                    stock--;
                }
            }

            var open = new List<Wait>();
            foreach (var request in pending) open.Add(new Wait(request, until));
            return (status, new Report(stock, issued, open, loans));
        }
    }
}
