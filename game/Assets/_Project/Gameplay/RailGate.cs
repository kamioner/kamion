namespace Game.Gameplay
{
    // One unaccompanied trailer and one receiving deadline, in simulation minutes.
    public static class RailGate
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, TooLate, OnTime }

        public readonly struct Result
        {
            public Status Outcome { get; }
            public long? LatestDeparture { get; }
            public long? Margin { get; }

            internal Result(Status outcome, long? latestDeparture = null, long? margin = null)
            {
                Outcome = outcome;
                LatestDeparture = latestDeparture;
                Margin = margin;
            }
        }

        public static Result Check(CargoFit.Feature? declared, long now, long closesAt,
            long drive, long queue, long inspection)
        {
            if (now < 0 || closesAt < 0 || drive < 0 || queue < 0 || inspection < 0)
                return new Result(Status.InvalidInput);

            switch (CargoFit.Check(CargoFit.Feature.Pallets, declared).Status)
            {
                case CargoFit.Verdict.Incompatible:
                    return new Result(Status.Incompatible);
                case CargoFit.Verdict.Compatible:
                    break;
                default:
                    return new Result(Status.Unknown);
            }

            // [start, end) can end at closing. Never sum unbounded durations.
            long latest = closesAt - inspection;
            if (latest < queue)
                return new Result(Status.NoSolution);
            latest -= queue;
            if (latest < drive)
                return new Result(Status.NoSolution);
            latest -= drive;

            long margin = latest - now;
            return new Result(margin < 0 ? Status.TooLate : Status.OnTime, latest, margin);
        }
    }
}
