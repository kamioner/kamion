using System;

namespace Game.Gameplay
{
    public static class QuarryHaulage
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Success }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly long? AmountGrosze;

            internal Result(Status outcome, long? amountGrosze = null)
            {
                Outcome = outcome;
                AmountGrosze = amountGrosze;
            }
        }

        public static Result Calculate(int confirmedKg, long groszePerTonne, long minimumGrosze,
            CargoFit.Feature? declared)
        {
            if (confirmedKg < 0 || groszePerTonne < 0 || minimumGrosze < 0)
                return new Result(Status.InvalidInput);

            switch (CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status)
            {
                case CargoFit.Verdict.Compatible: break;
                case CargoFit.Verdict.Incompatible: return new Result(Status.Incompatible);
                default: return new Result(Status.Unknown);
            }

            if (confirmedKg == 0)
                return new Result(Status.Success, 0);

            // The product of nonnegative Int32 and Int64 fits exactly in decimal.
            decimal rounded = Math.Round((decimal)confirmedKg * groszePerTonne / 1000m,
                MidpointRounding.AwayFromZero);
            if (rounded > long.MaxValue)
                return new Result(Status.NoSolution);

            return new Result(Status.Success, Math.Max((long)rounded, minimumGrosze));
        }
    }
}
