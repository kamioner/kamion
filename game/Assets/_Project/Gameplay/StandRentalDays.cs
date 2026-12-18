using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandRentalDays
    {
        public readonly struct Return
        {
            public readonly string Id;
            public readonly long Minute, Units;

            public Return(string id, long minute, long units)
            {
                Id = id;
                Minute = minute;
                Units = units;
            }
        }

        public readonly struct Issue
        {
            public readonly string Id;
            public readonly long Minute, Units;
            public readonly IReadOnlyList<Return> Returns;

            public Issue(string id, long minute, long units, params Return[] returns)
            {
                Id = id;
                Minute = minute;
                Units = units;
                Returns = returns;
            }
        }

        public readonly struct Charge
        {
            public readonly long OutsideUnits, CostGrosz;

            internal Charge(long units, long rate)
            {
                OutsideUnits = units;
                CostGrosz = checked(units * rate);
            }
        }

        // Minute zero is midnight. Validate the entire history, including later returns.
        // Invalid records throw ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, Charge? Result) Calculate(
            CargoFit.Feature? declared, long midnightMinute, long rateGrosz, IReadOnlyList<Issue> issues)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (midnightMinute < 0 || midnightMinute % (24 * 60) != 0)
                throw new ArgumentOutOfRangeException(nameof(midnightMinute));
            if (rateGrosz < 0) throw new ArgumentOutOfRangeException(nameof(rateGrosz));
            if (issues == null) throw new ArgumentNullException(nameof(issues));

            var issueIds = new HashSet<string>(StringComparer.Ordinal);
            var returnIds = new HashSet<string>(StringComparer.Ordinal);
            long outside = 0;
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.Id) || !issueIds.Add(issue.Id) ||
                    issue.Minute < 0 || issue.Units <= 0 || issue.Returns == null)
                    throw new ArgumentException("Invalid or duplicate issue.", nameof(issues));

                long remaining = issue.Units;
                long atMidnight = issue.Minute <= midnightMinute ? issue.Units : 0;
                foreach (var item in issue.Returns)
                {
                    if (string.IsNullOrWhiteSpace(item.Id) || !returnIds.Add(item.Id) ||
                        item.Minute < issue.Minute || item.Units <= 0 || item.Units > remaining)
                        throw new ArgumentException("Invalid, duplicate or excess return.", nameof(issues));

                    remaining -= item.Units;
                    if (item.Minute <= midnightMinute) atMidnight -= item.Units;
                }
                outside = checked(outside + atMidnight);
            }
            return (fit.Status, new Charge(outside, rateGrosz));
        }
    }
}
