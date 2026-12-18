using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicRacks
    {
        public enum Action { Issue, Return }
        public enum Outcome { Skipped, InvalidData, Settled, Open }
        public enum Error { InvalidTime, InvalidAction, UnknownRack, UnknownClient,
                            AlreadyIssued, NotIssued, WrongClient }

        public readonly struct Entry
        {
            public readonly string RackId;
            public readonly string ClientId;
            public readonly long Minute;
            public readonly Action Kind;

            public Entry(string rackId, string clientId, long minute, Action kind)
            {
                RackId = rackId;
                ClientId = clientId;
                Minute = minute;
                Kind = kind;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<(Entry Issue, long AgeMinutes)> Open;
            public readonly IReadOnlyList<(int Index, Entry Event, Error Reason)> Rejected;

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<(Entry, long)> open, List<(int, Entry, Error)> rejected)
            {
                Fit = fit;
                Status = status;
                Open = open.AsReadOnly();
                Rejected = rejected.AsReadOnly();
            }
        }

        private static bool ValidIds(IEnumerable<string> ids, out HashSet<string> known)
        {
            known = new HashSet<string>(StringComparer.Ordinal);
            if (ids == null) return false;
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id)) return false;
            return true;
        }

        // Minuty od wspólnego początku. Przy tej samej minucie decyduje kolejność wejścia.
        public static Result Reconcile(CargoFit.Feature? declared, long endMinute,
            IEnumerable<string> rackIds, IEnumerable<string> clientIds, IReadOnlyList<Entry> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var open = new List<(Entry Issue, long AgeMinutes)>();
            var rejected = new List<(int, Entry, Error)>();
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped, open, rejected);
            if (endMinute < 0 || events == null || !ValidIds(rackIds, out var racks) ||
                !ValidIds(clientIds, out var clients))
                return new Result(fit, Outcome.InvalidData, open, rejected);

            var active = new Dictionary<string, Entry>(StringComparer.Ordinal);
            long lastMinute = 0;
            for (int i = 0; i < events.Count; i++)
            {
                Entry e = events[i];
                Error error;
                if (e.Minute < lastMinute || e.Minute > endMinute) error = Error.InvalidTime;
                else if (!racks.Contains(e.RackId)) error = Error.UnknownRack;
                else if (!clients.Contains(e.ClientId)) error = Error.UnknownClient;
                else if (e.Kind == Action.Issue)
                {
                    if (!active.ContainsKey(e.RackId))
                    {
                        active.Add(e.RackId, e);
                        lastMinute = e.Minute;
                        continue;
                    }
                    error = Error.AlreadyIssued;
                }
                else if (e.Kind != Action.Return) error = Error.InvalidAction;
                else if (!active.TryGetValue(e.RackId, out var issue)) error = Error.NotIssued;
                else if (issue.ClientId != e.ClientId) error = Error.WrongClient;
                else
                {
                    active.Remove(e.RackId);
                    lastMinute = e.Minute;
                    continue;
                }
                rejected.Add((i, e, error));
            }

            foreach (Entry issue in active.Values)
                open.Add((issue, checked(endMinute - issue.Minute)));
            open.Sort((a, b) => a.AgeMinutes != b.AgeMinutes
                ? b.AgeMinutes.CompareTo(a.AgeMinutes)
                : string.CompareOrdinal(a.Issue.RackId, b.Issue.RackId));
            return new Result(fit, open.Count == 0 ? Outcome.Settled : Outcome.Open, open, rejected);
        }
    }
}
