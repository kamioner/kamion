using System;

namespace Game.Gameplay
{
    public static class StageTourStrike
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Infeasible, Success }

        // All timestamps are nonnegative minutes from one epoch. Operations use [start, end).
        // A missed deadline retains the earliest possible schedule for diagnostics.
        public static (Outcome Status, (long Ready, long LoadStart, long Departure,
            long TruckWait, long Overrun)? Schedule) Plan(
            string showId, CargoFit.Feature? declared, long showEnd, long audienceExit,
            long strikeMinutes, long truckArrival, long loadMinutes, long departureDeadline)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null);

            if (string.IsNullOrWhiteSpace(showId) || showEnd < 0 || audienceExit < 0 ||
                strikeMinutes < 0 || truckArrival < 0 || loadMinutes < 0 || departureDeadline < 0)
                return (Outcome.InvalidData, null);

            try
            {
                long ready = checked(Math.Max(showEnd, audienceExit) + strikeMinutes);
                long start = Math.Max(ready, truckArrival);
                long departure = checked(start + loadMinutes);
                long overrun = Math.Max(0, departure - departureDeadline);
                return (overrun == 0 ? Outcome.Success : Outcome.Infeasible,
                    (ready, start, departure, start - truckArrival, overrun));
            }
            catch (OverflowException)
            {
                return (Outcome.InvalidData, null);
            }
        }
    }
}
