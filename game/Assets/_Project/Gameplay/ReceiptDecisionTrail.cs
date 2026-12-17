using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptDecisionTrail
    {
        public enum Action { Open, Accept, Dismiss, Reopen }
        public enum Status { Unknown, Incompatible, InvalidInput, InvalidTransition, Complete }
        public enum State { Unseen, Open, Accepted, Dismissed }

        public readonly struct Entry
        {
            public readonly long Number;
            public readonly string Id;
            public readonly Action Kind;
            public readonly long Second;

            public Entry(long number, string id, Action kind, long second)
            {
                Number = number;
                Id = id;
                Kind = kind;
                Second = second;
            }
        }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly Entry? Error;
            public readonly State? Previous;
            public readonly IReadOnlyList<(string Id, long AgeSeconds)> Pending;

            internal Result(Status outcome, Entry? error = null, State? previous = null,
                IReadOnlyList<(string, long)> pending = null)
            {
                Outcome = outcome;
                Error = error;
                Previous = previous;
                Pending = pending ?? Array.Empty<(string, long)>();
            }
        }

        // One delivery. Entries through now are included; elapsed time covers [opened, now).
        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<Entry> entries,
            long now, bool reopenAfterAcceptance, bool reopenAfterDismissal)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (entries == null || now < 0) return new Result(Status.InvalidInput);

            var ordered = new List<Entry>(entries);
            ordered.Sort((a, b) => a.Number.CompareTo(b.Number));
            var cases = new Dictionary<string, (State State, long Since)>(StringComparer.Ordinal);
            long lastSecond = 0;
            for (int i = 0; i < ordered.Count; i++)
            {
                Entry e = ordered[i];
                if (e.Number < 0 || (i + 1 < ordered.Count && ordered[i + 1].Number == e.Number))
                    return new Result(Status.InvalidInput);
                if (string.IsNullOrWhiteSpace(e.Id) || e.Second < lastSecond || e.Second > now ||
                    e.Kind < Action.Open || e.Kind > Action.Reopen)
                    return new Result(Status.InvalidInput, e);
                lastSecond = e.Second;

                cases.TryGetValue(e.Id, out var prior);
                switch (e.Kind)
                {
                    case Action.Open when prior.State == State.Unseen:
                    case Action.Reopen when prior.State == State.Accepted && reopenAfterAcceptance:
                    case Action.Reopen when prior.State == State.Dismissed && reopenAfterDismissal:
                        cases[e.Id] = (State.Open, e.Second);
                        break;
                    case Action.Accept when prior.State == State.Open:
                        cases[e.Id] = (State.Accepted, e.Second);
                        break;
                    case Action.Dismiss when prior.State == State.Open:
                        cases[e.Id] = (State.Dismissed, e.Second);
                        break;
                    default:
                        return new Result(Status.InvalidTransition, e, prior.State);
                }
            }

            var pending = new List<(string Id, long AgeSeconds)>();
            foreach (var pair in cases)
                if (pair.Value.State == State.Open)
                    pending.Add((pair.Key, checked(now - pair.Value.Since)));
            pending.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return new Result(Status.Complete, pending: pending.AsReadOnly());
        }
    }
}
