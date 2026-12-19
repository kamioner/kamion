using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueHold
    {
        public enum Kind { Load = 1, Alarm, InspectionPassed, InspectionFailed, Issue }
        public enum State { Ready, Held, Issued }
        public enum Outcome { Applied, Blocked, NotOnBoard }

        public readonly struct Entry
        {
            public readonly Kind Action;
            public readonly string Id;

            public Entry(Kind action, string id = null)
            {
                Action = action;
                Id = id;
            }
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, State> Crates { get; }
            public IReadOnlyList<Outcome> Outcomes { get; }

            internal Result(SortedDictionary<string, State> crates, Outcome[] outcomes)
            {
                Crates = new System.Collections.ObjectModel.ReadOnlyDictionary<string, State>(crates);
                Outcomes = Array.AsReadOnly(outcomes);
            }
        }

        // Load defines a unique crate for this trip. Malformed logs throw, refused
        // operations keep their position in Outcomes and allow replay to continue.
        public static (CargoFit.Verdict Status, Result Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<Entry> log)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (log == null) throw new ArgumentNullException(nameof(log));

            // Indices avoid time arithmetic and keep each alarm constant-time.
            // A crate is held if its last clearance predates the latest alarm.
            const int issued = -2;
            const int failed = -1;
            int lastAlarm = 0;
            var clearance = new Dictionary<string, int>(StringComparer.Ordinal);
            var outcomes = new Outcome[log.Count];
            for (int i = 0; i < outcomes.Length; i++)
            {
                Entry entry = log[i];
                string id = entry.Id;
                if (entry.Action == Kind.Alarm)
                {
                    if (id != null) throw new ArgumentException($"Alarm with crate at {i}.", nameof(log));
                    lastAlarm = i;
                    continue;
                }

                if (entry.Action < Kind.Load || entry.Action > Kind.Issue ||
                    string.IsNullOrWhiteSpace(id) || id != id.Trim())
                    throw new ArgumentException($"Invalid entry at {i}.", nameof(log));

                if (entry.Action == Kind.Load)
                {
                    if (!clearance.TryAdd(id, i))
                        throw new ArgumentException($"Duplicate crate at {i}.", nameof(log));
                    continue;
                }

                if (!clearance.TryGetValue(id, out int index) || index == issued)
                {
                    outcomes[i] = Outcome.NotOnBoard;
                    continue;
                }

                switch (entry.Action)
                {
                    case Kind.InspectionPassed:
                        clearance[id] = i;
                        break;
                    case Kind.InspectionFailed:
                        clearance[id] = failed;
                        break;
                    case Kind.Issue:
                        if (index < lastAlarm) outcomes[i] = Outcome.Blocked;
                        else clearance[id] = issued;
                        break;
                }
            }

            var crates = new SortedDictionary<string, State>(StringComparer.Ordinal);
            foreach (var pair in clearance)
                crates.Add(pair.Key, pair.Value == issued ? State.Issued :
                    pair.Value < lastAlarm ? State.Held : State.Ready);
            return (fit.Status, new Result(crates, outcomes));
        }
    }
}
