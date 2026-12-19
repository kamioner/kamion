using System;

namespace Game.Gameplay
{
    public static class PotteryRunFreight
    {
        public readonly struct Tariff
        {
            public readonly long BaseGrosze;
            public readonly long UnitGrams;
            public readonly long PerUnitGrosze;
            public readonly long RoundTripDiscountGrosze;

            public Tariff(long baseGrosze, long unitGrams, long perUnitGrosze, long roundTripDiscountGrosze)
            {
                BaseGrosze = baseGrosze;
                UnitGrams = unitGrams;
                PerUnitGrosze = perUnitGrosze;
                RoundTripDiscountGrosze = roundTripDiscountGrosze;
            }
        }

        // A missing amount with Compatible means invalid data or an out-of-range price.
        public static (CargoFit.Verdict Verdict, long? AmountGrosze) Calculate(
            CargoFit.Feature? declared, long outboundGrams, long returnGrams, Tariff tariff)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (outboundGrams < 0 || returnGrams < 0 || tariff.UnitGrams <= 0 ||
                tariff.BaseGrosze < 0 || tariff.PerUnitGrosze < 0 || tariff.RoundTripDiscountGrosze < 0)
                return (verdict, null);

            // Decimal keeps integer intermediates exact even when only the discounted price fits Int64.
            decimal units = (decimal)Units(outboundGrams, tariff.UnitGrams) + Units(returnGrams, tariff.UnitGrams);
            long discount = outboundGrams > 0 && returnGrams > 0 ? tariff.RoundTripDiscountGrosze : 0;
            try
            {
                decimal amount = tariff.BaseGrosze + units * tariff.PerUnitGrosze - discount;
                return (verdict, (long)Math.Max(0m, amount));
            }
            catch (OverflowException)
            {
                return (verdict, null);
            }
        }

        private static long Units(long grams, long unitGrams) =>
            grams == 0 ? 0 : 1 + (grams - 1) / unitGrams;
    }
}
