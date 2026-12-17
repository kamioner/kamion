using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainWash
    {
        public enum Rule { Forbidden, Allowed, WashRequired }
        public enum Decision { InvalidInput, MissingRule, Forbidden, WashRequired, Allowed }

        // A null decision means CargoFit stopped the check. Keys are ordered product IDs.
        // All timestamps are nonnegative simulation minutes from the same epoch.
        public static (CargoFit.Verdict Fit, Decision? Result) Check(
            CargoFit.Feature? declared, string previous, string next,
            long unloadedAt, long? washedAt, long loadingAt,
            IReadOnlyDictionary<(string Previous, string Next), Rule> matrix)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (matrix == null || string.IsNullOrWhiteSpace(previous) || string.IsNullOrWhiteSpace(next)
                || unloadedAt < 0 || loadingAt < unloadedAt || washedAt < 0)
                return (fit, Decision.InvalidInput);

            if (!matrix.TryGetValue((previous, next), out var rule))
                return (fit, Decision.MissingRule);

            switch (rule)
            {
                case Rule.Forbidden:
                    return (fit, Decision.Forbidden);
                case Rule.Allowed:
                    return (fit, Decision.Allowed);
                case Rule.WashRequired:
                    // Compare completion directly to both boundaries, even at long.MaxValue.
                    return (fit, washedAt >= unloadedAt && washedAt <= loadingAt
                        ? Decision.Allowed : Decision.WashRequired);
                default:
                    return (fit, Decision.InvalidInput);
            }
        }
    }
}
