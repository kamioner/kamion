using System;

namespace Game.Gameplay
{
    public static class GritBlendOrder
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Output masses follow the input bin order. Only complete positive batches count.
        public static (Outcome Status, long FirstKg, long SecondKg) Plan(
            CargoFit.Feature? declared, string firstId, string secondId,
            long firstParts, long secondParts, long firstStockKg, long secondStockKg, long limitKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0, 0);

            if (string.IsNullOrWhiteSpace(firstId) || string.IsNullOrWhiteSpace(secondId) ||
                string.Equals(firstId, secondId, StringComparison.Ordinal) ||
                firstParts <= 0 || secondParts <= 0 ||
                firstStockKg < 0 || secondStockKg < 0 || limitKg < 0)
                return (Outcome.InvalidInput, 0, 0);

            long divisor = Gcd(firstParts, secondParts);
            long first = firstParts / divisor;
            long second = secondParts / divisor;

            // Compare before adding, even when the smallest batch exceeds long.MaxValue.
            if (first > limitKg - second)
                return (Outcome.NoSolution, 0, 0);

            checked
            {
                long batches = Math.Min(limitKg / (first + second),
                    Math.Min(firstStockKg / first, secondStockKg / second));
                if (batches == 0)
                    return (Outcome.NoSolution, 0, 0);

                return (Outcome.Success, batches * first, batches * second);
            }
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0)
                (a, b) = (b, a % b);
            return a;
        }
    }
}
