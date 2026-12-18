using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeRackDeposit
    {
        public enum Action { Issue, Return }
        public enum Refusal { None, AlreadyIssued, NotIssued, WrongRecipient }

        public readonly struct Entry
        {
            public readonly long Minute;
            public readonly Action Kind;
            public readonly string RackId;
            public readonly string RecipientId;
            public readonly long CurrentRateGr;

            public Entry(long minute, Action kind, string rackId, string recipientId, long currentRateGr)
            {
                Minute = minute;
                Kind = kind;
                RackId = rackId;
                RecipientId = recipientId;
                CurrentRateGr = currentRateGr;
            }
        }

        public sealed class Report
        {
            // One row per input entry. Positive amounts open deposits, negative amounts refund them.
            public IReadOnlyList<(Entry Event, Refusal Reason, long ChangeGr)> Journal { get; }
            public IReadOnlyList<(string RecipientId, string RackId, long AmountGr)> Open { get; }
            public IReadOnlyDictionary<string, long> OpenGrByRecipient { get; }

            internal Report(List<(Entry, Refusal, long)> journal, List<(string, string, long)> open,
                SortedDictionary<string, long> totals)
            {
                Journal = journal.AsReadOnly();
                Open = open.AsReadOnly();
                OpenGrByRecipient = new System.Collections.ObjectModel.ReadOnlyDictionary<string, long>(totals);
            }
        }

        // Rack IDs define the inventory. Recipients are identified directly by the events.
        public static (CargoFit.Verdict Status, Report Result) Replay(CargoFit.Feature? declared,
            IEnumerable<string> rackIds, IEnumerable<Entry> events)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (rackIds == null) throw new ArgumentNullException(nameof(rackIds));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var inventory = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in rackIds)
                if (string.IsNullOrWhiteSpace(id) || !inventory.Add(id))
                    throw new ArgumentException("Missing or duplicate rack ID.", nameof(rackIds));

            var active = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var journal = new List<(Entry, Refusal, long)>();
            long previous = 0;
            foreach (var e in events)
            {
                if (!inventory.Contains(e.RackId) || string.IsNullOrWhiteSpace(e.RecipientId))
                    throw new ArgumentException("Undefined rack or missing recipient.", nameof(events));
                if (e.Minute < previous || e.CurrentRateGr < 0 ||
                    (e.Kind != Action.Issue && e.Kind != Action.Return))
                    throw new ArgumentOutOfRangeException(nameof(events));
                previous = e.Minute;

                bool issued = active.TryGetValue(e.RackId, out var original);
                var reason = Refusal.None;
                long change = 0;
                if (e.Kind == Action.Issue)
                {
                    if (issued) reason = Refusal.AlreadyIssued;
                    else
                    {
                        active.Add(e.RackId, e);
                        change = e.CurrentRateGr;
                    }
                }
                else if (!issued) reason = Refusal.NotIssued;
                else if (original.RecipientId != e.RecipientId) reason = Refusal.WrongRecipient;
                else
                {
                    active.Remove(e.RackId);
                    change = -original.CurrentRateGr;
                }

                if (reason == Refusal.None)
                {
                    totals.TryGetValue(e.RecipientId, out long amount);
                    totals[e.RecipientId] = checked(amount + change);
                }
                journal.Add((e, reason, change));
            }

            var open = new List<(string Recipient, string Rack, long Amount)>();
            foreach (var e in active.Values)
                open.Add((e.RecipientId, e.RackId, e.CurrentRateGr));
            open.Sort((x, y) =>
            {
                int order = string.CompareOrdinal(x.Recipient, y.Recipient);
                return order != 0 ? order : string.CompareOrdinal(x.Rack, y.Rack);
            });
            return (status, new Report(journal, open, totals));
        }
    }
}
