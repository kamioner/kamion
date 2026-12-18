using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeReturnCredit
    {
        public enum Decision { Accepted, NoProof, AlreadySettled, Opened, TooEarly, Expired }

        public sealed class PurchaseLine
        {
            public readonly string Id;
            public readonly long UnitGrosze, FromMinute, UntilMinute;
            public readonly int DeductionBps;
            public readonly IReadOnlyList<string> CartonIds;

            public PurchaseLine(string id, long unitGrosze, int deductionBps,
                long fromMinute, long untilMinute, params string[] cartonIds)
            {
                Id = id;
                UnitGrosze = unitGrosze;
                DeductionBps = deductionBps;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                CartonIds = cartonIds;
            }
        }

        public readonly struct Return
        {
            public readonly string CartonId;
            public readonly long Minute;
            public readonly bool Opened;

            public Return(string cartonId, long minute, bool opened)
            {
                CartonId = cartonId;
                Minute = minute;
                Opened = opened;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<(string CartonId, Decision Decision)> Events;
            public readonly IReadOnlyList<(string LineId, long Gross, long Deduction, long Credit)> Lines;
            public readonly long CreditGrosze;

            internal Result(List<(string, Decision)> events,
                List<(string, long, long, long)> lines, long credit)
            {
                Events = events.AsReadOnly();
                Lines = lines.AsReadOnly();
                CreditGrosze = credit;
            }
        }

        private const int Basis = 10000;

        private static void RequireId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing ID.");
        }

        // Invalid definitions throw. A valid request can yield only rejections.
        public static (CargoFit.Verdict Status, Result Credit) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<PurchaseLine> purchases,
            IReadOnlyList<string> settledIds, IReadOnlyList<Return> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (purchases == null) throw new ArgumentNullException(nameof(purchases));
            if (settledIds == null) throw new ArgumentNullException(nameof(settledIds));
            if (returns == null) throw new ArgumentNullException(nameof(returns));

            var lines = new SortedDictionary<string, PurchaseLine>(StringComparer.Ordinal);
            var proof = new Dictionary<string, PurchaseLine>(StringComparer.Ordinal);
            foreach (var line in purchases)
            {
                if (line == null || line.CartonIds == null || line.CartonIds.Count == 0)
                    throw new ArgumentException("Missing purchase line or cartons.", nameof(purchases));
                RequireId(line.Id);
                if (line.UnitGrosze < 0 || line.DeductionBps < 0 || line.DeductionBps > Basis ||
                    line.FromMinute < 0 || line.UntilMinute <= line.FromMinute)
                    throw new ArgumentOutOfRangeException(nameof(purchases));
                lines.Add(line.Id, line);
                foreach (string id in line.CartonIds)
                {
                    RequireId(id);
                    proof.Add(id, line);
                }
            }

            var settled = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in settledIds)
            {
                RequireId(id);
                if (!settled.Add(id)) throw new ArgumentException("Duplicate settlement.", nameof(settledIds));
            }

            var events = new List<(string, Decision)>();
            var totals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in returns)
            {
                string id = item.CartonId;
                RequireId(id);
                if (item.Minute < 0) throw new ArgumentOutOfRangeException(nameof(returns));
                Decision decision;
                if (settled.Contains(id)) decision = Decision.AlreadySettled;
                else if (!proof.TryGetValue(id, out var line)) decision = Decision.NoProof;
                else if (item.Opened) decision = Decision.Opened;
                else if (item.Minute < line.FromMinute) decision = Decision.TooEarly;
                else if (item.Minute >= line.UntilMinute) decision = Decision.Expired;
                else
                {
                    decision = Decision.Accepted;
                    settled.Add(id);
                    totals.TryGetValue(line.Id, out long previous);
                    totals[line.Id] = checked(previous + line.UnitGrosze);
                }
                events.Add((id, decision));
            }

            var credits = new List<(string, long, long, long)>();
            long total = 0;
            foreach (var line in lines.Values)
            {
                if (!totals.TryGetValue(line.Id, out long gross)) continue;
                // Split before multiplying so even Int64.MaxValue fits at 100%.
                long deduction = gross / Basis * line.DeductionBps
                    + gross % Basis * line.DeductionBps / Basis;
                long credit = gross - deduction;
                credits.Add((line.Id, gross, deduction, credit));
                total = checked(total + credit);
            }
            return (fit.Status, new Result(events, credits, total));
        }
    }
}
