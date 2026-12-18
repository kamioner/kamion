using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightDeposit
    {
        public enum Condition { Returned = 1, Missing, Damaged }
        public enum Status { Unknown, Incompatible, InvalidData, Settled }

        public readonly struct Item
        {
            public readonly string Id;
            public readonly long DepositGr;
            public readonly Condition State;
            public readonly long? EstimateGr;

            public Item(string id, long depositGr, Condition state, long? estimateGr = null)
            {
                Id = id;
                DepositGr = depositGr;
                State = state;
                EstimateGr = estimateGr;
            }
        }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly long? RefundGr;
            public readonly long? DeductionGr;

            internal Result(Status status, long? refundGr = null, long? deductionGr = null)
            {
                Status = status;
                RefundGr = refundGr;
                DeductionGr = deductionGr;
            }
        }

        public static Result Settle(CargoFit.Feature? declared, IReadOnlyList<Item> items)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (items == null || items.Count == 0) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0, deducted = 0;
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.DepositGr < 0 || item.EstimateGr < 0 ||
                    item.DepositGr > long.MaxValue - total)
                    return invalid;

                total += item.DepositGr;
                // Each deduction is bounded by its deposit, so their sum cannot exceed total.
                switch (item.State)
                {
                    case Condition.Returned:
                        break;
                    case Condition.Missing:
                        deducted += item.DepositGr;
                        break;
                    case Condition.Damaged:
                        if (!item.EstimateGr.HasValue) return invalid;
                        deducted += Math.Min(item.EstimateGr.Value, item.DepositGr);
                        break;
                    default:
                        return invalid;
                }
            }

            return new Result(Status.Settled, total - deducted, deducted);
        }
    }
}
