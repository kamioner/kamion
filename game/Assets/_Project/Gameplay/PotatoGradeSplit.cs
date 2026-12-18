namespace Game.Gameplay
{
    public static class PotatoGradeSplit
    {
        public enum Status { Unknown, Incompatible, InvalidData, WithinTolerance, OutsideTolerance }

        public readonly struct Result
        {
            public Status State { get; }
            // Positive means part of the net mass is unaccounted for.
            public long? DifferenceGrams { get; }

            internal Result(Status state, long? differenceGrams = null)
            {
                State = state;
                DifferenceGrams = differenceGrams;
            }
        }

        public static Result Check(CargoFit.Feature? declared, long netGrams, long edibleGrams,
            long industrialGrams, long wasteGrams, long toleranceGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (netGrams < 0 || edibleGrams < 0 || industrialGrams < 0 ||
                wasteGrams < 0 || toleranceGrams < 0)
                return new Result(Status.InvalidData);

            if (edibleGrams > long.MaxValue - industrialGrams ||
                edibleGrams + industrialGrams > long.MaxValue - wasteGrams)
                return new Result(Status.InvalidData);

            long difference = netGrams - (edibleGrams + industrialGrams + wasteGrams);
            bool matches = difference >= -toleranceGrams && difference <= toleranceGrams;
            return new Result(matches ? Status.WithinTolerance : Status.OutsideTolerance, difference);
        }
    }
}
