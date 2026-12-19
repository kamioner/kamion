using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmDryWait
    {
        public readonly struct Rule
        {
            public readonly int MaxDifferenceTenths;
            public readonly long WaitMinutes;

            public Rule(int maxDifferenceTenths, long waitMinutes)
            {
                MaxDifferenceTenths = maxDifferenceTenths;
                WaitMinutes = waitMinutes;
            }
        }

        public enum Outcome { InvalidData, NoRule, OnTime, Late }

        // A single deadline includes equality. Minutes run continuously across midnight.
        public static (CargoFit.Verdict Fit, Outcome? Status, long? WaitMinutes, long? ReadyMinute)
            Evaluate(CargoFit.Feature? declared, int crateTenths, int roomTenths,
                long arrivalMinute, long deadlineMinute, IReadOnlyList<Rule> rules)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null, null);

            if (arrivalMinute < 0 || deadlineMinute < 0 || rules == null || rules.Count == 0)
                return (fit, Outcome.InvalidData, null, null);

            long difference = Math.Abs((long)crateTenths - roomTenths);
            int previous = -1;
            long? wait = null;
            // Validate the entire table even when the first row matches.
            for (int i = 0; i < rules.Count; i++)
            {
                Rule rule = rules[i];
                if (rule.MaxDifferenceTenths <= previous || rule.WaitMinutes < 0)
                    return (fit, Outcome.InvalidData, null, null);

                if (!wait.HasValue && difference <= rule.MaxDifferenceTenths)
                    wait = rule.WaitMinutes;
                previous = rule.MaxDifferenceTenths;
            }

            if (!wait.HasValue)
                return (fit, Outcome.NoRule, null, null);
            if (wait.Value > long.MaxValue - arrivalMinute)
                return (fit, Outcome.InvalidData, null, null);

            long ready = arrivalMinute + wait.Value;
            return (fit, ready <= deadlineMinute ? Outcome.OnTime : Outcome.Late, wait, ready);
        }
    }
}
