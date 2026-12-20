using System;

namespace Game.Gameplay
{
    public static class FerryChange
    {
        public enum Status { Unknown, Incompatible, MissingAmount, InvalidAmount, Overflow, Calculated }

        public readonly struct Result
        {
            public Status State { get; }
            // Positive balance is due from the passenger. Null means no quote.
            public long? BalanceGr { get; }
            public long? SurchargeGr => BalanceGr.HasValue ? Math.Max(0L, BalanceGr.Value) : (long?)null;
            public long? RefundGr => BalanceGr.HasValue ? Math.Max(0L, -BalanceGr.Value) : (long?)null;

            internal Result(Status state, long? balanceGr = null)
            {
                State = state;
                BalanceGr = balanceGr;
            }
        }

        public static Result Calculate(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? newTicketGr, long? changeFeeGr, long? recognizedCreditGr)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);

            if (!newTicketGr.HasValue || !changeFeeGr.HasValue || !recognizedCreditGr.HasValue)
                return new Result(Status.MissingAmount);
            if (newTicketGr < 0 || changeFeeGr < 0 || recognizedCreditGr < 0)
                return new Result(Status.InvalidAmount);

            // Apply credit first so a representable net balance always fits.
            long net = newTicketGr.Value - recognizedCreditGr.Value;
            if (net > long.MaxValue - changeFeeGr.Value)
                return new Result(Status.Overflow);

            return new Result(Status.Calculated, net + changeFeeGr.Value);
        }
    }
}
