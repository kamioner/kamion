using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapMargin
    {
        public enum Status { Blocked, InvalidData, Compared }

        public sealed class Offer
        {
            public readonly string Id;
            public readonly long PaymentGr;
            public readonly long FeesGr;
            public readonly IReadOnlyList<long> FuelMlByLeg;

            public Offer(string id, long paymentGr, long feesGr, IReadOnlyList<long> fuelMlByLeg)
            {
                Id = id;
                PaymentGr = paymentGr;
                FeesGr = feesGr;
                FuelMlByLeg = fuelMlByLeg;
            }
        }

        public readonly struct Comparison
        {
            public readonly long FirstMarginGr;
            public readonly long SecondMarginGr;
            public readonly long DifferenceGr; // First minus second.
            public readonly string PreferredId;
            public bool IsTie => DifferenceGr == 0;

            internal Comparison(Offer first, Offer second, long a, long b)
            {
                FirstMarginGr = a;
                SecondMarginGr = b;
                DifferenceGr = checked(a - b);
                PreferredId = a > b || (a == b && string.CompareOrdinal(first.Id, second.Id) < 0)
                    ? first.Id : second.Id;
            }
        }

        public static (CargoFit.Verdict Fit, Status State, Comparison? Result) Compare(
            CargoFit.Feature? declared, Offer first, Offer second, int priceGrPerLitre)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            try
            {
                if (priceGrPerLitre <= 0 || !TryMargin(first, priceGrPerLitre, out long a) ||
                    !TryMargin(second, priceGrPerLitre, out long b) ||
                    string.Equals(first.Id, second.Id, StringComparison.Ordinal))
                    return (fit, Status.InvalidData, null);

                return (fit, Status.Compared, new Comparison(first, second, a, b));
            }
            catch (OverflowException)
            {
                return (fit, Status.InvalidData, null);
            }
        }

        private static bool TryMargin(Offer offer, int price, out long margin)
        {
            margin = 0;
            if (offer == null || string.IsNullOrWhiteSpace(offer.Id) ||
                offer.PaymentGr < 0 || offer.FeesGr < 0 ||
                offer.FuelMlByLeg == null || offer.FuelMlByLeg.Count == 0)
                return false;

            long totalMl = 0;
            foreach (long ml in offer.FuelMlByLeg)
            {
                if (ml < 0) return false;
                totalMl = checked(totalMl + ml);
            }

            // Decimal holds the exact product even for Int64.MaxValue * Int32.MaxValue.
            decimal cost = decimal.Round((decimal)totalMl * price / 1000m, 0, MidpointRounding.AwayFromZero);
            margin = checked(offer.PaymentGr - offer.FeesGr - (long)cost);
            return true;
        }
    }
}
