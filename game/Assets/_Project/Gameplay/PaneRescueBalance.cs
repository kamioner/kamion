using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueBalance
    {
        public enum Side { Left, Right }
        public enum Action { Add, Remove }
        public enum Outcome { InvalidData, WithinLimit, Exceeded }

        public readonly struct Step
        {
            public readonly int Number;
            public readonly long DifferenceGmm;
            public Side? Heavier => DifferenceGmm == 0 ? (Side?)null :
                DifferenceGmm > 0 ? Side.Left : Side.Right;

            internal Step(int number, long left, long right)
            {
                Number = number;
                DifferenceGmm = left - right;
            }
        }

        // Empty rack initially. Steps are one-based, positive difference means left.
        // Status is absent when blocked by CargoFit. Invalid sequences expose no partial trace.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Step> Steps, Step? FirstExceeded)
            Evaluate(CargoFit.Feature? declared, long limitGmm,
                IReadOnlyList<(string Id, long MassG, long ArmMm)> crates,
                IReadOnlyList<(string Id, Side Side, Action Action)> operations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null, null);

            var invalid = (fit, (Outcome?)Outcome.InvalidData, (IReadOnlyList<Step>)null, (Step?)null);
            if (limitGmm < 0 || crates == null || operations == null)
                return invalid;

            var moments = new Dictionary<string, long>(StringComparer.Ordinal);
            var loaded = new Dictionary<string, Side>(StringComparer.Ordinal);
            var steps = new List<Step>();
            Step? first = null;
            long left = 0, right = 0;
            try
            {
                foreach (var crate in crates)
                {
                    if (string.IsNullOrWhiteSpace(crate.Id) || crate.MassG <= 0 || crate.ArmMm <= 0 ||
                        moments.ContainsKey(crate.Id))
                        return invalid;
                    moments.Add(crate.Id, checked(crate.MassG * crate.ArmMm));
                }

                foreach (var op in operations)
                {
                    if (op.Id == null || !moments.TryGetValue(op.Id, out long moment) ||
                        (op.Side != Side.Left && op.Side != Side.Right))
                        return invalid;

                    if (op.Action == Action.Add)
                    {
                        if (loaded.ContainsKey(op.Id)) return invalid;
                        loaded.Add(op.Id, op.Side);
                    }
                    else if (op.Action == Action.Remove)
                    {
                        if (!loaded.TryGetValue(op.Id, out Side side) || side != op.Side)
                            return invalid;
                        loaded.Remove(op.Id);
                        moment = -moment;
                    }
                    else return invalid;

                    if (op.Side == Side.Left) left = checked(left + moment);
                    else right = checked(right + moment);

                    // Both totals are nonnegative, so subtraction and Abs fit in Int64.
                    var step = new Step(steps.Count + 1, left, right);
                    steps.Add(step);
                    if (!first.HasValue && Math.Abs(step.DifferenceGmm) > limitGmm)
                        first = step;
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }

            return (fit, first.HasValue ? Outcome.Exceeded : Outcome.WithinLimit,
                steps.AsReadOnly(), first);
        }
    }
}
