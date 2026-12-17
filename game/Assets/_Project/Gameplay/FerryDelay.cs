namespace Game.Gameplay
{
    public static class FerryDelay
    {
        public enum Status { Unknown, Incompatible, InvalidRange, Overflow, Calculated }
        public enum Arrival { BeforeWindow, InWindow, Late }

        public readonly struct Forecast
        {
            public readonly long DeliveryMinute;
            public readonly long PlannedMarginMinutes;
            public readonly long MarginMinutes;
            public readonly long ChangeMinutes;
            public readonly Arrival Timing;

            internal Forecast(long planned, long predicted, long start, long end)
            {
                DeliveryMinute = predicted;
                PlannedMarginMinutes = end - planned;
                MarginMinutes = end - predicted;
                ChangeMinutes = MarginMinutes - PlannedMarginMinutes;
                Timing = predicted < start ? Arrival.BeforeWindow :
                    predicted < end ? Arrival.InWindow : Arrival.Late;
            }
        }

        // Absolute simulation minutes since epoch. Measure from physical arrival,
        // before any wait for opening. The closing minute is excluded.
        public static (Status State, Forecast? Result) Evaluate(
            CargoFit.Feature? required, CargoFit.Feature? declared,
            long? plannedDock, long? predictedDock, long? exitMinutes, long? driveMinutes,
            long? windowStart, long? windowEnd)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible ||
                !plannedDock.HasValue || !predictedDock.HasValue ||
                !exitMinutes.HasValue || !driveMinutes.HasValue ||
                !windowStart.HasValue || !windowEnd.HasValue)
                return (Status.Unknown, null);

            if (plannedDock < 0 || predictedDock < 0 || exitMinutes < 0 || driveMinutes < 0 ||
                windowStart < 0 || windowEnd <= windowStart)
                return (Status.InvalidRange, null);

            // Nonnegative times bound both margins and their difference to ±long.MaxValue.
            long latestDock = System.Math.Max(plannedDock.Value, predictedDock.Value);
            if (exitMinutes.Value > long.MaxValue - latestDock ||
                driveMinutes.Value > long.MaxValue - latestDock - exitMinutes.Value)
                return (Status.Overflow, null);

            long transfer = exitMinutes.Value + driveMinutes.Value;
            return (Status.Calculated, new Forecast(plannedDock.Value + transfer,
                predictedDock.Value + transfer, windowStart.Value, windowEnd.Value));
        }
    }
}
