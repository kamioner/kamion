using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>One visit and one tariff per call. Repeated wait events are allowed.</summary>
    public static class StageFreightWaitFee
    {
        public enum Status { Unknown, Incompatible, InvalidData, Calculated }

        public readonly struct Wait
        {
            public readonly string Id;
            public readonly long From, To;
            public readonly bool Approved;

            public Wait(string id, long from, long to, bool approved)
            {
                Id = id;
                From = from;
                To = to;
                Approved = approved;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long ApprovedMinutes, BillableMinutes, Blocks, FeeGrosze;

            internal Result(Status state, long approved = 0, long billable = 0,
                long blocks = 0, long fee = 0)
            {
                State = state;
                ApprovedMinutes = approved;
                BillableMinutes = billable;
                Blocks = blocks;
                FeeGrosze = fee;
            }
        }

        // Times are simulation minutes [From, To). The caller supplies only this visit's events.
        public static Result Calculate(CargoFit.Feature? declared, string visitId,
            IReadOnlyList<Wait> waits, long freeMinutes, long blockMinutes, long groszePerBlock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (string.IsNullOrWhiteSpace(visitId) || waits == null ||
                freeMinutes < 0 || blockMinutes <= 0 || groszePerBlock < 0)
                return new Result(Status.InvalidData);

            var approved = new List<Wait>();
            foreach (var wait in waits)
            {
                if (string.IsNullOrWhiteSpace(wait.Id) || wait.From < 0 || wait.To <= wait.From)
                    return new Result(Status.InvalidData);
                if (wait.Approved) approved.Add(wait);
            }

            approved.Sort((a, b) =>
            {
                int order = a.From.CompareTo(b.From);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Only add the uncovered suffix. Disjoint lengths sum to at most the last end.
            long end = 0, minutes = 0;
            foreach (var wait in approved)
            {
                if (wait.To <= end) continue;
                minutes += wait.To - Math.Max(end, wait.From);
                end = wait.To;
            }

            long billable = Math.Max(0L, minutes - freeMinutes);
            long blocks = billable == 0 ? 0 : 1 + (billable - 1) / blockMinutes;
            if (blocks > 0 && groszePerBlock > long.MaxValue / blocks)
                return new Result(Status.InvalidData);

            return new Result(Status.Calculated, minutes, billable, blocks, blocks * groszePerBlock);
        }
    }
}
