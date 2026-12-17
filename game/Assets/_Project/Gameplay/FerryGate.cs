using System;

namespace Game.Gameplay
{
    public static class FerryGate
    {
        public enum State { Unknown, Incompatible, InvalidRange, Overflow, Fits, Missed }

        public readonly struct Result
        {
            public readonly State Status;
            public readonly long? WaitMinutes;
            public readonly long? SlackMinutes;

            internal Result(State status, long? wait = null, long? slack = null)
            {
                Status = status;
                WaitMinutes = wait;
                SlackMinutes = slack;
            }
        }

        // Absolute simulation minutes from one epoch. Entry window is [open, close).
        public static Result Check(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? arrival, long? open, long? close, long? serviceMinutes)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(State.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible ||
                !arrival.HasValue || !open.HasValue || !close.HasValue || !serviceMinutes.HasValue)
                return new Result(State.Unknown);

            if (arrival < 0 || open < 0 || close <= open || serviceMinutes < 0)
                return new Result(State.InvalidRange);

            long start = Math.Max(arrival.Value, open.Value);
            if (serviceMinutes.Value > long.MaxValue - start)
                return new Result(State.Overflow);

            long finish = start + serviceMinutes.Value;
            long slack = close.Value - finish;
            bool fits = start < close.Value && slack >= 0;
            return new Result(fits ? State.Fits : State.Missed, start - arrival.Value, slack);
        }
    }
}
