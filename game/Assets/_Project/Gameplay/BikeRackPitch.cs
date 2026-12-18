namespace Game.Gameplay
{
    public static class BikeRackPitch
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // LastMm is measured from the left edge, and absent when there is no holder.
        public static (Outcome Status, long Count, int? LastMm) Calculate(
            CargoFit.Feature? declared, int lengthMm, int leftMarginMm, int rightMarginMm, int pitchMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, 0, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0, null);

            if (lengthMm < 0 || leftMarginMm < 0 || rightMarginMm < 0 || pitchMm <= 0)
                return (Outcome.InvalidInput, 0, null);

            long spanMm = (long)lengthMm - leftMarginMm - rightMarginMm;
            if (spanMm < 0)
                return (Outcome.NoSolution, 0, null);

            // The first holder needs no interval, even when both margins meet.
            long intervals = spanMm / pitchMm;
            int lastMm = checked((int)(leftMarginMm + intervals * pitchMm));
            return (Outcome.Success, intervals + 1, lastMm);
        }
    }
}
