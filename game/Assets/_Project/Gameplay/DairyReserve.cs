namespace Game.Gameplay
{
    public static class DairyReserve
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Deficit, Success }

        // Equipment takes precedence. Only Success gives a wait, including zero minutes.
        public static (Outcome Status, long WaitMinutes, long DeficitWh) Calculate(
            CargoFit.Feature? declared, int availableWh, int reserveWh, int onwardWh, int idlePowerW)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0, 0);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Unknown, 0, 0);

            if (availableWh < 0 || reserveWh < 0 || onwardWh < 0 || idlePowerW <= 0)
                return (Outcome.InvalidInput, 0, 0);

            // Widen before subtraction. Even int.MaxValue Wh * 60 fits in long.
            long surplusWh = (long)availableWh - reserveWh - onwardWh;
            if (surplusWh < 0)
                return (Outcome.Deficit, 0, -surplusWh);

            return (Outcome.Success, surplusWh * 60 / idlePowerW, 0);
        }
    }
}
