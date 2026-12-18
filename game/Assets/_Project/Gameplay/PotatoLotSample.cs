namespace Game.Gameplay
{
    public static class PotatoLotSample
    {
        public enum Decision { Unknown, Incompatible, InvalidData, NoAssessment, Accepted, Rejected }

        public static Decision Evaluate(CargoFit.Feature? declared, int examined, int damaged, int limitPerMille)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return Decision.Incompatible;
            if (fit.Status != CargoFit.Verdict.Compatible) return Decision.Unknown;

            if (examined < 0 || damaged < 0 || damaged > examined ||
                limitPerMille < 0 || limitPerMille > 1000)
                return Decision.InvalidData;
            if (examined == 0) return Decision.NoAssessment;

            // Both products fit in long even for int.MaxValue tubers.
            return damaged * 1000L <= (long)examined * limitPerMille
                ? Decision.Accepted
                : Decision.Rejected;
        }
    }
}
