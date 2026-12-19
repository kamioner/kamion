using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackDeposit
    {
        public enum Status { InvalidInput, NoSolution, Settled }

        public enum Action { Issue = 1, Return = 2 }

        // Minute is a simulation instant. RateGr is the tariff at this event, in grosze.
        public readonly struct Event
        {
            public readonly long Minute;
            public readonly Action Kind;
            public readonly string RackId;
            public readonly long RateGr;

            public Event(long minute, Action kind, string rackId, long rateGr)
            {
                Minute = minute;
                Kind = kind;
                RackId = rackId;
                RateGr = rateGr;
            }
        }

        public readonly struct OpenIssue
        {
            public readonly string RackId;
            public readonly long DepositGr;
            public readonly long IssuedMinute;

            internal OpenIssue(string rackId, long depositGr, long issuedMinute)
            {
                RackId = rackId;
                DepositGr = depositGr;
                IssuedMinute = issuedMinute;
            }
        }

        public sealed class Snapshot
        {
            public Event Event { get; }
            public long RefundGr { get; }
            public long OpenBalanceGr { get; }
            public IReadOnlyList<OpenIssue> Open { get; }

            internal Snapshot(Event item, long refundGr, long openBalanceGr, List<OpenIssue> open)
            {
                Event = item;
                RefundGr = refundGr;
                OpenBalanceGr = openBalanceGr;
                Open = open.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Snapshot> Journal { get; }
            public long RefundedGr { get; }
            public long OpenBalanceGr { get; }
            public int? FailedIndex { get; }

            internal Result(Status state, List<Snapshot> journal, long refundedGr,
                long openBalanceGr, int? failedIndex)
            {
                State = state;
                Journal = journal.AsReadOnly();
                RefundedGr = refundedGr;
                OpenBalanceGr = openBalanceGr;
                FailedIndex = failedIndex;
            }
        }

        private readonly struct Held
        {
            public readonly long DepositGr;
            public readonly long IssuedMinute;

            public Held(long depositGr, long issuedMinute)
            {
                DepositGr = depositGr;
                IssuedMinute = issuedMinute;
            }
        }

        // WORKING_VALUE inputs are fictional. Issue stores RateGr as the original deposit.
        // Return refunds that stored amount; a later RateGr never changes the refund.
        // Journal keeps event order. Open racks after each event use ordinal ID order.
        // NoSolution means a valid sequence that issues an open rack or returns a closed one.
        public static Result Evaluate(IReadOnlyList<Event> events)
        {
            var empty = Empty(Status.InvalidInput);
            if (events == null)
                return empty;

            var copy = new Event[events.Count];
            long previousMinute = 0;
            for (int i = 0; i < events.Count; i++)
            {
                var item = events[i];
                if (!ValidId(item.RackId) || !ValidAction(item.Kind) ||
                    item.Minute < 0 || item.RateGr < 0)
                    return empty;
                if (i > 0 && item.Minute < previousMinute)
                    return empty;
                previousMinute = item.Minute;
                copy[i] = item;
            }

            var open = new Dictionary<string, Held>(StringComparer.Ordinal);
            var journal = new List<Snapshot>(copy.Length);
            long refunded = 0;
            long balance = 0;
            try
            {
                for (int i = 0; i < copy.Length; i++)
                {
                    var item = copy[i];
                    long refund = 0;
                    if (item.Kind == Action.Issue)
                    {
                        if (open.ContainsKey(item.RackId))
                            return Empty(Status.NoSolution, i);
                        open.Add(item.RackId, new Held(item.RateGr, item.Minute));
                        balance = checked(balance + item.RateGr);
                    }
                    else
                    {
                        if (!open.TryGetValue(item.RackId, out var held))
                            return Empty(Status.NoSolution, i);
                        open.Remove(item.RackId);
                        refund = held.DepositGr;
                        balance -= held.DepositGr;
                        refunded = checked(refunded + refund);
                    }

                    journal.Add(new Snapshot(item, refund, balance, SnapshotOpen(open)));
                }
            }
            catch (OverflowException)
            {
                return empty;
            }

            return new Result(Status.Settled, journal, refunded, balance, null);
        }

        static List<OpenIssue> SnapshotOpen(Dictionary<string, Held> open)
        {
            var list = new List<OpenIssue>(open.Count);
            foreach (var pair in open)
                list.Add(new OpenIssue(pair.Key, pair.Value.DepositGr, pair.Value.IssuedMinute));
            list.Sort((a, b) => string.CompareOrdinal(a.RackId, b.RackId));
            return list;
        }

        static Result Empty(Status status, int? failedIndex = null) =>
            new Result(status, new List<Snapshot>(), 0, 0, failedIndex);

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool ValidAction(Action kind) =>
            kind == Action.Issue || kind == Action.Return;
    }
}
