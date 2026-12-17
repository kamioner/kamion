namespace Game.Gameplay
{
    public static class BulkDensityRange
    {
        public enum Verdict { Unknown, Incompatible, InvalidInput, Overflow, Certain, Conditional, Impossible }

        /// <summary>Whole kilograms, grams per litre and litres. Both density endpoints are possible.</summary>
        public static (Verdict Status, long? MinLitres, long? MaxLitres) Check(
            long massKg, long minGramsPerLitre, long maxGramsPerLitre,
            long capacityLitres, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Verdict.Incompatible, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Verdict.Unknown, null, null);

            if (massKg <= 0 || minGramsPerLitre <= 0 ||
                maxGramsPerLitre < minGramsPerLitre || capacityLitres < 0)
                return (Verdict.InvalidInput, null, null);

            // Decimal holds every Int64 mass converted to grams without overflow.
            decimal grams = massKg * 1000m;
            decimal max = RequiredLitres(grams, minGramsPerLitre);
            if (max > long.MaxValue)
                return (Verdict.Overflow, null, null);

            long min = (long)RequiredLitres(grams, maxGramsPerLitre);
            var status = capacityLitres >= max ? Verdict.Certain
                : capacityLitres >= min ? Verdict.Conditional : Verdict.Impossible;
            return (status, min, (long)max);
        }

        static decimal RequiredLitres(decimal grams, long density)
        {
            // Remove the remainder before division so even a tiny fraction adds a litre.
            decimal remainder = grams % density;
            return (grams - remainder) / density + (remainder == 0 ? 0 : 1);
        }
    }
}
