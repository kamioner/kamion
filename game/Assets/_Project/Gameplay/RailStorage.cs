namespace Game.Gameplay
{
    public static class RailStorage
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Overflow, Quoted }

        public readonly struct Result
        {
            public Status Outcome { get; }
            public long? Units { get; }
            public long? TotalGrosze { get; }

            internal Result(Status outcome, long? units = null, long? totalGrosze = null)
            {
                Outcome = outcome;
                Units = units;
                TotalGrosze = totalGrosze;
            }
        }

        // One pickup proposal. Null means the caller found no pickup slot.
        // Occupancy is [readyMinute, pickupMinute) in simulation minutes.
        public static Result Quote(CargoFit.Feature? declared, long readyMinute, long? pickupMinute,
            long freeMinutes, long unitMinutes, long groszePerUnit)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);

            if (readyMinute < 0 || pickupMinute < readyMinute || freeMinutes < 0 ||
                unitMinutes <= 0 || groszePerUnit < 0)
                return new Result(Status.InvalidInput);
            if (!pickupMinute.HasValue)
                return new Result(Status.NoSolution);

            // Subtract durations to avoid overflowing an absolute free-period end.
            long paidMinutes = pickupMinute.Value - readyMinute - freeMinutes;
            long units = paidMinutes <= 0 ? 0 : 1 + (paidMinutes - 1) / unitMinutes;
            if (units > 0 && groszePerUnit > long.MaxValue / units)
                return new Result(Status.Overflow);

            return new Result(Status.Quoted, units, units * groszePerUnit);
        }
    }
}
