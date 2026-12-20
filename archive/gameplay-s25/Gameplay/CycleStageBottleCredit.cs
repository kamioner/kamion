using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageBottleCredit
    {
        public enum Outcome { NoTransport, InvalidData, Settled, Infeasible }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly int Issued;
            public readonly long UnitGrosz;

            public Batch(string id, int issued, long unitGrosz)
            {
                Id = id;
                Issued = issued;
                UnitGrosz = unitGrosz;
            }
        }

        public readonly struct Return
        {
            public readonly string BatchId;
            public readonly int Good, Damaged;

            public Return(string batchId, int good, int damaged)
            {
                BatchId = batchId;
                Good = good;
                Damaged = damaged;
            }
        }

        public sealed class Settlement
        {
            public long RefundGrosz { get; }
            public long DeductionGrosz { get; }
            public long OpenGrosz { get; }
            public IReadOnlyList<int> RejectedIndices { get; }

            internal Settlement(long refund, long deduction, long open, List<int> rejected)
            {
                RefundGrosz = refund;
                DeductionGrosz = deduction;
                OpenGrosz = open;
                RejectedIndices = rejected.AsReadOnly();
            }
        }

        // Infeasible retains accepted entries and reports zero-based indices of rejected returns.
        public static (CargoFit.Verdict Fit, Outcome Status, Settlement Plan) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, IReadOnlyList<Return> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NoTransport, null);
            if (batches == null || returns == null)
                return (fit, Outcome.InvalidData, null);

            var stock = new Dictionary<string, (int Left, long Unit)>(StringComparer.Ordinal);
            long total = 0;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Issued <= 0 ||
                    batch.UnitGrosz <= 0 || stock.ContainsKey(batch.Id) ||
                    batch.UnitGrosz > (long.MaxValue - total) / batch.Issued)
                    return (fit, Outcome.InvalidData, null);

                total += batch.Issued * batch.UnitGrosz;
                stock.Add(batch.Id, (batch.Issued, batch.UnitGrosz));
            }

            long refund = 0, deduction = 0;
            var rejected = new List<int>();
            for (int i = 0; i < returns.Count; i++)
            {
                var item = returns[i];
                if (item.Good < 0 || item.Damaged < 0 || (item.Good == 0 && item.Damaged == 0) ||
                    item.BatchId == null || !stock.TryGetValue(item.BatchId, out var batch))
                    return (fit, Outcome.InvalidData, null);

                if ((long)item.Good + item.Damaged > batch.Left)
                {
                    rejected.Add(i);
                    continue;
                }

                // Both payments together are bounded by the validated initial deposit.
                stock[item.BatchId] = (batch.Left - item.Good - item.Damaged, batch.Unit);
                refund += item.Good * batch.Unit;
                deduction += item.Damaged * batch.Unit;
            }

            var status = rejected.Count == 0 ? Outcome.Settled : Outcome.Infeasible;
            return (fit, status, new Settlement(refund, deduction, total - refund - deduction, rejected));
        }
    }
}
