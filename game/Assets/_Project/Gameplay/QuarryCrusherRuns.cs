namespace Game.Gameplay
{
    public static class QuarryCrusherRuns
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Overflow, InsufficientFeed, Ready }

        // InsufficientFeed still reports the full plan so the caller can order the deficit.
        public static (Status State, long Runs, long RequiredFeedKg, long MissingFeedKg) Calculate(
            CargoFit.Feature? declared, long targetKg, long feedPerRunKg,
            long productPerRunKg, long availableFeedKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, 0, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, 0, 0, 0);

            if (targetKg < 0 || availableFeedKg < 0 || feedPerRunKg <= 0 ||
                productPerRunKg <= 0 || productPerRunKg > feedPerRunKg)
                return (Status.InvalidInput, 0, 0, 0);

            // Round up without adding to a potentially maximal target.
            long runs = targetKg == 0 ? 0 : 1 + (targetKg - 1) / productPerRunKg;
            if (runs > long.MaxValue / feedPerRunKg)
                return (Status.Overflow, 0, 0, 0);

            long required = runs * feedPerRunKg;
            if (required > availableFeedKg)
                return (Status.InsufficientFeed, runs, required, required - availableFeedKg);

            return (Status.Ready, runs, required, 0);
        }
    }
}
