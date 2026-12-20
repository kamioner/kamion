using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeSealChain
    {
        public enum ActionKind { Transfer, Replace }
        public enum Outcome { Complete, InvalidData, Infeasible }
        public enum Reason { None, Definition, EventData, OutsideWindow, WrongHolder, WrongSeal, OutsideWorkshop, SameSeal }

        public readonly struct Entry
        {
            public readonly string Id, Holder, Seal, Recipient, NewSeal;
            public readonly ActionKind Kind;
            public readonly long Start, Duration;

            public Entry(string id, ActionKind kind, string holder, string seal, long start,
                long duration, string recipient = null, string newSeal = null)
            {
                Id = id;
                Kind = kind;
                Holder = holder;
                Seal = seal;
                Start = start;
                Duration = duration;
                Recipient = recipient;
                NewSeal = newSeal;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly Reason Failure;
            // Accepted is also the zero-based index of the first rejected entry.
            public readonly int Accepted;
            public readonly (string Holder, string Seal, long Minute)? LastCertain;

            internal Result(Outcome status, Reason failure, int accepted = 0,
                (string, string, long)? lastCertain = null)
            {
                Status = status;
                Failure = failure;
                Accepted = accepted;
                LastCertain = lastCertain;
            }
        }

        static bool Valid(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // One crate. The workshop is a registered holder. Times are absolute simulation minutes.
        public static (CargoFit.Verdict Fit, Result? Operation) Check(CargoFit.Feature? declared,
            IReadOnlyList<string> holders, string workshop, string initialHolder, string initialSeal,
            long from, long until, IReadOnlyList<Entry> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            var invalid = new Result(Outcome.InvalidData, Reason.Definition);
            if (holders == null || history == null || !Valid(initialSeal) || from < 0 || until <= from)
                return (fit, invalid);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in holders)
                if (!Valid(id) || !known.Add(id)) return (fit, invalid);
            if (!known.Contains(workshop) || !known.Contains(initialHolder)) return (fit, invalid);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var state = (Holder: initialHolder, Seal: initialSeal, Minute: from);
            for (int i = 0; i < history.Count; i++)
            {
                Entry e = history[i];
                bool transfer = e.Kind == ActionKind.Transfer;
                bool validPayload = transfer
                    ? known.Contains(e.Recipient) && e.Recipient != e.Holder && e.NewSeal == null
                    : e.Kind == ActionKind.Replace && Valid(e.NewSeal) && e.Recipient == null;
                if (!Valid(e.Id) || !seen.Add(e.Id) || !known.Contains(e.Holder) || !Valid(e.Seal) ||
                    !validPayload || e.Start < 0 || e.Duration < 0 || e.Start > long.MaxValue - e.Duration)
                    return (fit, new Result(Outcome.InvalidData, Reason.EventData, i, state));

                long end = e.Start + e.Duration;
                Reason failure = Reason.None;
                if (e.Start < state.Minute || e.Start >= until || end > until) failure = Reason.OutsideWindow;
                else if (e.Holder != state.Holder) failure = Reason.WrongHolder;
                else if (e.Seal != state.Seal) failure = Reason.WrongSeal;
                else if (!transfer && e.Holder != workshop) failure = Reason.OutsideWorkshop;
                else if (!transfer && e.NewSeal == state.Seal) failure = Reason.SameSeal;

                if (failure != Reason.None)
                    return (fit, new Result(Outcome.Infeasible, failure, i, state));

                state = transfer ? (e.Recipient, state.Seal, end) : (state.Holder, e.NewSeal, end);
            }
            return (fit, new Result(Outcome.Complete, Reason.None, history.Count, state));
        }
    }
}
