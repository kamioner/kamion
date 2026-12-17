using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairySeal
    {
        public enum Action { Inspect, Open, Reseal, Depart }
        public enum Outcome
        {
            NotEvaluated, InvalidInput, MissingInspection, UnauthorizedOpening,
            MissingReseal, UnexpectedAction, NumberMismatch, ReusedNumber,
            MissingDeparture, Success
        }

        public readonly struct Entry
        {
            public readonly Action Kind;
            public readonly string Number;
            public readonly bool Authorized;

            public Entry(Action kind, string number, bool authorized = false)
            {
                Kind = kind;
                Number = number;
                Authorized = authorized;
            }
        }

        // Entries are in execution order. Open records the removed number,
        // Reseal the replacement. Depart is terminal and records the outgoing number.
        // Index is zero-based, Count for a missing final step, -1 outside the log.
        // While open, ExpectedNumber identifies the last verified seal until replacement.
        public static (CargoFit.Verdict Fit, Outcome Status, int Index, string ExpectedNumber)
            Check(CargoFit.Feature? declared, string initialNumber, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.NotEvaluated, -1, null);
            if (entries == null || entries.Count < 0 || !ValidNumber(initialNumber))
                return (fit.Status, Outcome.InvalidInput, -1, null);

            string expected = initialNumber;
            var used = new HashSet<string>(StringComparer.Ordinal) { expected };
            bool inspected = false;
            bool open = false;
            bool departed = false;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                if (!ValidNumber(entry.Number) || entry.Kind < Action.Inspect || entry.Kind > Action.Depart)
                    return (fit.Status, Outcome.InvalidInput, i, expected);
                if (departed || (!open && entry.Kind == Action.Reseal))
                    return (fit.Status, Outcome.UnexpectedAction, i, expected);
                if (open)
                {
                    if (entry.Kind != Action.Reseal)
                        return (fit.Status, Outcome.MissingReseal, i, expected);
                    if (!used.Add(entry.Number))
                        return (fit.Status, Outcome.ReusedNumber, i, expected);
                    expected = entry.Number;
                    open = false;
                    inspected = true;
                    continue;
                }

                if (!inspected && entry.Kind != Action.Inspect)
                    return (fit.Status, Outcome.MissingInspection, i, expected);
                if (!string.Equals(entry.Number, expected, StringComparison.Ordinal))
                    return (fit.Status, Outcome.NumberMismatch, i, expected);

                switch (entry.Kind)
                {
                    case Action.Inspect:
                        inspected = true;
                        break;
                    case Action.Open:
                        if (!entry.Authorized)
                            return (fit.Status, Outcome.UnauthorizedOpening, i, expected);
                        open = true;
                        break;
                    case Action.Depart:
                        departed = true;
                        break;
                }
            }

            Outcome result = departed ? Outcome.Success :
                open ? Outcome.MissingReseal :
                inspected ? Outcome.MissingDeparture : Outcome.MissingInspection;
            return (fit.Status, result, departed ? -1 : entries.Count, expected);
        }

        static bool ValidNumber(string number) =>
            !string.IsNullOrWhiteSpace(number) && number.Trim() == number;
    }
}
