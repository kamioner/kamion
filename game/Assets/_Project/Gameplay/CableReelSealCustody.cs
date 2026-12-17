using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelSealCustody
    {
        public enum Operation { Open, Issue, Close }
        public enum Outcome { Skipped, Success, InvalidData, Refused }

        public readonly struct Entry
        {
            public readonly Operation Kind;
            public readonly string Seal;
            public readonly int Meters;

            public Entry(Operation kind, string seal = null, int meters = 0)
            {
                Kind = kind;
                Seal = seal;
                Meters = meters;
            }
        }

        public readonly struct State
        {
            public readonly int RemainingMeters;
            public readonly string ActiveSeal;
            public bool IsOpen => ActiveSeal == null;

            internal State(int remainingMeters, string activeSeal)
            {
                RemainingMeters = remainingMeters;
                ActiveSeal = activeSeal;
            }
        }

        // One reel per history. Index is zero-based, -1 if no entry failed.
        // State covers only accepted entries and is absent before initialization.
        public static (CargoFit.Verdict Fit, Outcome Status, State? Current, int Index) Replay(
            CargoFit.Feature? declared, string initialSeal, int initialMeters, IReadOnlyList<Entry> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, null, -1);
            if (string.IsNullOrWhiteSpace(initialSeal) || initialMeters < 0 || history == null)
                return (fit, Outcome.InvalidData, null, -1);

            var used = new HashSet<string>(StringComparer.Ordinal) { initialSeal };
            var state = new State(initialMeters, initialSeal);
            for (int i = 0; i < history.Count; i++)
            {
                Entry entry = history[i];
                switch (entry.Kind)
                {
                    case Operation.Open:
                    case Operation.Close:
                        if (string.IsNullOrWhiteSpace(entry.Seal) || entry.Meters != 0)
                            return (fit, Outcome.InvalidData, state, i);

                        if (entry.Kind == Operation.Open)
                        {
                            if (!string.Equals(state.ActiveSeal, entry.Seal, StringComparison.Ordinal))
                                return (fit, Outcome.Refused, state, i);
                            state = new State(state.RemainingMeters, null);
                        }
                        else
                        {
                            if (!state.IsOpen || !used.Add(entry.Seal))
                                return (fit, Outcome.Refused, state, i);
                            state = new State(state.RemainingMeters, entry.Seal);
                        }
                        break;

                    case Operation.Issue:
                        if (entry.Meters <= 0 || entry.Seal != null)
                            return (fit, Outcome.InvalidData, state, i);
                        if (!state.IsOpen || entry.Meters > state.RemainingMeters)
                            return (fit, Outcome.Refused, state, i);
                        state = new State(checked(state.RemainingMeters - entry.Meters), null);
                        break;

                    default:
                        return (fit, Outcome.InvalidData, state, i);
                }
            }
            return (fit, Outcome.Success, state, -1);
        }
    }
}
