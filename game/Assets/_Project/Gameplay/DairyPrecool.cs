namespace Game.Gameplay
{
    public static class DairyPrecool
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoWindow, Scheduled }

        // Times are nonnegative simulation minutes from one epoch. Cooling starts now.
        // Temperatures are tenths of a degree Celsius, rate is tenths per minute.
        public static (Outcome Status, long? CoolingMinutes, long? StartMinute) Plan(
            CargoFit.Feature? declared, int currentTenths, int targetTenths, int rate,
            long now, long opens, long closes, long loadingMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, null, null);

            if (rate <= 0 || now < 0 || opens < 0 || closes <= opens || loadingMinutes <= 0)
                return (Outcome.InvalidInput, null, null);

            long delta = (long)currentTenths - targetTenths;
            long cooling = delta <= 0 ? 0 : 1 + (delta - 1) / rate;

            // Compare before adding so even a deadline at long.MaxValue is safe.
            long latestStart = closes - loadingMinutes;
            if (opens > latestStart || now > latestStart || cooling > latestStart - now)
                return (Outcome.NoWindow, cooling, null);

            return (Outcome.Scheduled, cooling, System.Math.Max(opens, now + cooling));
        }
    }
}
