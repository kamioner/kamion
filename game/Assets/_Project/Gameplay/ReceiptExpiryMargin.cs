using System;

namespace Game.Gameplay
{
    public static class ReceiptExpiryMargin
    {
        public enum Verdict
        {
            Unknown, Incompatible, MissingData, InvalidData, Expired, TooShort, MeetsMinimum
        }

        // Expiry is exclusive. Only a matching product rule can supply the minimum.
        public static (Verdict Status, long? FullDays) Check(
            CargoFit.Feature? declared, string productId, string ruleProductId,
            long? receiptSeconds, long? expirySeconds, long? minimumDays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Verdict.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Verdict.Unknown, null);

            if (string.IsNullOrWhiteSpace(productId) || string.IsNullOrWhiteSpace(ruleProductId) ||
                !StringComparer.Ordinal.Equals(productId, ruleProductId) ||
                !receiptSeconds.HasValue || !expirySeconds.HasValue || !minimumDays.HasValue)
                return (Verdict.MissingData, null);
            if (receiptSeconds < 0 || expirySeconds < 0 || minimumDays < 0)
                return (Verdict.InvalidData, null);
            if (receiptSeconds >= expirySeconds)
                return (Verdict.Expired, 0L);

            // Ordered nonnegative timestamps bound the difference even at long.MaxValue.
            long days = (expirySeconds.Value - receiptSeconds.Value) / 86_400L;
            return (days < minimumDays.Value ? Verdict.TooShort : Verdict.MeetsMinimum, days);
        }
    }
}
