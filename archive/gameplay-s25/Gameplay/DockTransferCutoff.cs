namespace Game.Gameplay
{
    public static class DockTransferCutoff
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Overflow, Calculated }
        public enum Phase { None, Unload, Transfer, Load }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? SlackMinutes;
            public readonly Phase FirstLatePhase;

            internal Result(Status state, long? slackMinutes = null, Phase firstLatePhase = Phase.None)
            {
                State = state;
                SlackMinutes = slackMinutes;
                FirstLatePhase = firstLatePhase;
            }
        }

        // Absolute simulation minutes from one epoch. Each phase occupies [start, end).
        public static Result Evaluate(long arrivalMinute, long departureMinute,
            long unloadMinutes, long transferMinutes, long loadMinutes, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Incompatible);

            if (arrivalMinute < 0 || departureMinute < 0 ||
                unloadMinutes < 0 || transferMinutes < 0 || loadMinutes < 0)
                return new Result(Status.InvalidInput);

            if (unloadMinutes > long.MaxValue - arrivalMinute)
                return new Result(Status.Overflow);
            long unloaded = arrivalMinute + unloadMinutes;
            if (transferMinutes > long.MaxValue - unloaded)
                return new Result(Status.Overflow);
            long transferred = unloaded + transferMinutes;
            if (loadMinutes > long.MaxValue - transferred)
                return new Result(Status.Overflow);
            long loaded = transferred + loadMinutes;

            Phase late = unloaded > departureMinute ? Phase.Unload
                : transferred > departureMinute ? Phase.Transfer
                : loaded > departureMinute ? Phase.Load : Phase.None;
            return new Result(Status.Calculated, departureMinute - loaded, late);
        }
    }
}
